// Muse Unity Bridge v0.1 (prototype)
// Lets Muse (remote agent) operate this Unity Editor over a private
// Tailscale network: hierarchy read, GameObject creation, component
// attach (scripts / Collider / Rigidbody ...), serialized property
// editing, prefab creation, scene save, play mode, console read.
//
// Safety design:
// - Binds ONLY to the Tailscale interface IP (100.64.0.0/10) when present,
//   otherwise loopback only. Never binds LAN/internet interfaces.
// - First connection from an unknown IP is rejected (403) and shown in
//   the Muse Bridge window; nothing runs until you click Accept.
// - No arbitrary code execution command. Only the whitelisted commands
//   in Execute() below.
// - Turn it off anytime with the Enable toggle in the window.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MuseBridge
{
    [Serializable]
    public class BridgeRequest
    {
        public string command = "";
        public string path = "";       // hierarchy path, e.g. "Player/Body"
        public string name = "";       // new object name / rename target
        public string type = "";       // component type name
        public string parent = "";     // parent hierarchy path ("" = root)
        public string primitive = "";  // Cube/Sphere/Capsule/Cylinder/Plane/Quad/Empty
        public string property = "";   // serialized property name, e.g. m_Size
        public string value = "";      // value as string
        public string valueType = "";  // float/int/bool/string/vector3/vector2/color/enum/object
        public float x, y, z;
        public float rx, ry, rz;
        public float sx = 1f, sy = 1f, sz = 1f;
        public bool hasPosition, hasRotation, hasScale;
        public bool flag;
    }

    [Serializable]
    public class BridgeResponse
    {
        public bool ok;
        public string message = "";
        public string data = "";
    }

    [InitializeOnLoad]
    public static class MuseBridgeServer
    {
        const string PrefEnabled = "MuseBridge.Enabled";
        const string PrefPort = "MuseBridge.Port";
        const string PrefAllowedIp = "MuseBridge.AllowedIp";

        static TcpListener listener;
        static Thread acceptThread;
        static volatile bool running;

        public static string Status = "Stopped";
        public static string BindAddress = "";
        public static string PendingIp = "";
        public static string LastLog = "";

        static readonly ConcurrentQueue<Job> queue = new ConcurrentQueue<Job>();
        static readonly List<string> consoleBuffer = new List<string>();
        static readonly object consoleLock = new object();

        class Job
        {
            public string body;
            public string remoteIp;
            public int statusCode = 200;
            public string responseJson = "";
            public string logLine = "";
            public ManualResetEvent done = new ManualResetEvent(false);
        }

        public static bool Enabled
        {
            get { return EditorPrefs.GetBool(PrefEnabled, false); }
            set { EditorPrefs.SetBool(PrefEnabled, value); }
        }

        public static int Port
        {
            get { return EditorPrefs.GetInt(PrefPort, 8765); }
            set { EditorPrefs.SetInt(PrefPort, value); }
        }

        public static string AllowedIp
        {
            get { return EditorPrefs.GetString(PrefAllowedIp, ""); }
            set { EditorPrefs.SetString(PrefAllowedIp, value); }
        }

        static MuseBridgeServer()
        {
            EditorApplication.update += PumpQueue;
            Application.logMessageReceived += OnLog;
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
            EditorApplication.quitting += Stop;
            if (Enabled)
                EditorApplication.delayCall += Start;
        }

        static void OnLog(string condition, string stackTrace, LogType type)
        {
            lock (consoleLock)
            {
                consoleBuffer.Add("[" + type + "] " + condition);
                if (consoleBuffer.Count > 200)
                    consoleBuffer.RemoveRange(0, consoleBuffer.Count - 200);
            }
        }

        static IPAddress FindTailscaleIp()
        {
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                    {
                        var ip = ua.Address;
                        if (ip.AddressFamily != AddressFamily.InterNetwork) continue;
                        var b = ip.GetAddressBytes();
                        // Tailscale CGNAT range 100.64.0.0/10
                        if (b[0] == 100 && b[1] >= 64 && b[1] <= 127)
                            return ip;
                    }
                }
            }
            catch (Exception e)
            {
                LastLog = "Tailscale IP search failed: " + e.Message;
            }
            return null;
        }

        public static void Start()
        {
            if (running) return;
            try
            {
                var ip = FindTailscaleIp();
                bool viaTailscale = ip != null;
                if (ip == null) ip = IPAddress.Loopback;
                listener = new TcpListener(ip, Port);
                listener.Start();
                running = true;
                BindAddress = ip + ":" + Port;
                Status = viaTailscale
                    ? "Running (Tailscale only) " + BindAddress
                    : "Running (loopback only - Tailscale not found) " + BindAddress;
                acceptThread = new Thread(AcceptLoop) { IsBackground = true, Name = "MuseBridge" };
                acceptThread.Start();
                LastLog = Status;
            }
            catch (Exception e)
            {
                Status = "Start failed: " + e.Message;
                LastLog = Status;
                running = false;
            }
            MuseBridgeWindow.RepaintIfOpen();
        }

        public static void Stop()
        {
            running = false;
            try { if (listener != null) listener.Stop(); } catch { }
            listener = null;
            Status = "Stopped";
            MuseBridgeWindow.RepaintIfOpen();
        }

        static void AcceptLoop()
        {
            while (running)
            {
                TcpClient client = null;
                try
                {
                    client = listener.AcceptTcpClient();
                    var c = client;
                    ThreadPool.QueueUserWorkItem(_ => HandleClient(c));
                }
                catch (SocketException) { if (!running) break; }
                catch (ObjectDisposedException) { break; }
                catch (Exception e)
                {
                    LastLog = "Accept error: " + e.Message;
                    if (client != null) try { client.Close(); } catch { }
                }
            }
        }

        static void HandleClient(TcpClient client)
        {
            // Background thread: socket I/O only. All Unity APIs (JsonUtility,
            // EditorPrefs, scene access) run on the Editor main thread via
            // PumpQueue; calling them here throws and drops the connection.
            string remoteIp = "";
            try
            {
                remoteIp = ((IPEndPoint)client.Client.RemoteEndPoint).Address.ToString();
                client.ReceiveTimeout = 15000;
                client.SendTimeout = 15000;
                using (var stream = client.GetStream())
                {
                    string body = ReadHttpBody(stream);
                    var job = new Job { body = body, remoteIp = remoteIp };
                    queue.Enqueue(job);
                    if (!job.done.WaitOne(30000))
                    {
                        job.statusCode = 504;
                        job.responseJson = "{\"ok\":false,\"message\":\"timeout waiting for Editor main thread\",\"data\":\"\"}";
                    }
                    WriteResponseRaw(stream, job.statusCode, job.responseJson);
                }
            }
            catch (Exception e)
            {
                LastLog = "Client error (" + remoteIp + "): " + e.Message;
            }
            finally
            {
                try { client.Close(); } catch { }
            }
        }

        static string ReadHttpBody(NetworkStream stream)
        {
            var headerBytes = new List<byte>();
            var buf = new byte[4096];
            int headerEnd = -1;
            int totalRead = 0;
            var all = new List<byte>();
            while (headerEnd < 0)
            {
                int n = stream.Read(buf, 0, buf.Length);
                if (n <= 0) break;
                for (int i = 0; i < n; i++) all.Add(buf[i]);
                totalRead += n;
                headerEnd = IndexOfHeaderEnd(all);
                if (totalRead > 65536) break;
            }
            if (headerEnd < 0) return "";
            string header = Encoding.ASCII.GetString(all.GetRange(0, headerEnd).ToArray());
            int contentLength = 0;
            foreach (var line in header.Split(new[] { "\r\n" }, StringSplitOptions.None))
            {
                if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                    int.TryParse(line.Substring(15).Trim(), out contentLength);
            }
            int bodyStart = headerEnd + 4;
            while (all.Count - bodyStart < contentLength)
            {
                int n = stream.Read(buf, 0, buf.Length);
                if (n <= 0) break;
                for (int i = 0; i < n; i++) all.Add(buf[i]);
            }
            int avail = Math.Min(contentLength, all.Count - bodyStart);
            if (avail <= 0) return "";
            return Encoding.UTF8.GetString(all.GetRange(bodyStart, avail).ToArray());
        }

        static int IndexOfHeaderEnd(List<byte> data)
        {
            for (int i = 0; i + 3 < data.Count; i++)
                if (data[i] == 13 && data[i + 1] == 10 && data[i + 2] == 13 && data[i + 3] == 10)
                    return i;
            return -1;
        }

        static void WriteResponseRaw(NetworkStream stream, int statusCode, string json)
        {
            byte[] body = Encoding.UTF8.GetBytes(json);
            string header = "HTTP/1.1 " + statusCode + " OK\r\n" +
                            "Content-Type: application/json; charset=utf-8\r\n" +
                            "Content-Length: " + body.Length + "\r\n" +
                            "Connection: close\r\n\r\n";
            byte[] head = Encoding.ASCII.GetBytes(header);
            stream.Write(head, 0, head.Length);
            stream.Write(body, 0, body.Length);
            stream.Flush();
        }

        static void PumpQueue()
        {
            Job job;
            while (queue.TryDequeue(out job))
            {
                try
                {
                    BridgeResponse resp;
                    if (AllowedIp.Length == 0 || AllowedIp != job.remoteIp)
                    {
                        PendingIp = job.remoteIp;
                        resp = new BridgeResponse
                        {
                            ok = false,
                            message = "pending_approval: click Accept in Window > Muse Bridge",
                            data = job.remoteIp
                        };
                        job.statusCode = 403;
                        job.logLine = "Connection pending approval from " + job.remoteIp;
                    }
                    else
                    {
                        BridgeRequest req = null;
                        try { req = JsonUtility.FromJson<BridgeRequest>(job.body); }
                        catch (Exception e) { resp = Fail("bad json: " + e.Message); job.statusCode = 400; job.responseJson = JsonUtility.ToJson(resp); job.logLine = resp.message; LastLog = job.logLine; job.done.Set(); continue; }
                        if (req == null || string.IsNullOrEmpty(req.command))
                        {
                            resp = Fail("empty command");
                            job.statusCode = 400;
                        }
                        else
                        {
                            resp = Execute(req);
                        }
                        job.logLine = (req != null ? req.command : "?") + " -> " +
                            (resp.ok ? "ok" : "FAIL: " + resp.message);
                    }
                    job.responseJson = JsonUtility.ToJson(resp);
                }
                catch (Exception e)
                {
                    job.statusCode = 500;
                    job.responseJson = JsonUtility.ToJson(Fail(e.GetType().Name + ": " + e.Message));
                    job.logLine = "error: " + e.Message;
                }
                LastLog = job.logLine;
                job.done.Set();
                MuseBridgeWindow.RepaintIfOpen();
            }
        }

        static BridgeResponse Ok(string message, string data = "")
        {
            return new BridgeResponse { ok = true, message = message, data = data };
        }

        static BridgeResponse Fail(string message)
        {
            return new BridgeResponse { ok = false, message = message, data = "" };
        }

        // ---------- command execution (Editor main thread) ----------

        static BridgeResponse Execute(BridgeRequest r)
        {
            switch (r.command)
            {
                case "ping":
                case "status":
                    return Ok("pong", "unity=" + Application.unityVersion +
                        "\nscene=" + SceneManager.GetActiveScene().path +
                        "\nplaying=" + EditorApplication.isPlaying +
                        "\ncompiling=" + EditorApplication.isCompiling);

                case "hierarchy":
                    return Ok("hierarchy", DumpHierarchy());

                case "create":
                    return CmdCreate(r);

                case "add_component":
                    return CmdAddComponent(r);

                case "get_component":
                    return CmdGetComponent(r);

                case "set_property":
                    return CmdSetProperty(r);

                case "set_transform":
                    {
                        var go = FindByPath(r.path);
                        if (go == null) return Fail("not found: " + r.path);
                        Undo.RecordObject(go.transform, "Muse set_transform");
                        if (r.hasPosition) go.transform.localPosition = new Vector3(r.x, r.y, r.z);
                        if (r.hasRotation) go.transform.localEulerAngles = new Vector3(r.rx, r.ry, r.rz);
                        if (r.hasScale) go.transform.localScale = new Vector3(r.sx, r.sy, r.sz);
                        MarkDirty(go);
                        return Ok("transform set", PathOf(go));
                    }

                case "set_active":
                    {
                        var go = FindByPath(r.path);
                        if (go == null) return Fail("not found: " + r.path);
                        Undo.RecordObject(go, "Muse set_active");
                        go.SetActive(r.flag);
                        MarkDirty(go);
                        return Ok("active=" + r.flag, PathOf(go));
                    }

                case "rename":
                    {
                        var go = FindByPath(r.path);
                        if (go == null) return Fail("not found: " + r.path);
                        Undo.RecordObject(go, "Muse rename");
                        go.name = r.name;
                        MarkDirty(go);
                        return Ok("renamed", PathOf(go));
                    }

                case "set_parent":
                    {
                        var go = FindByPath(r.path);
                        if (go == null) return Fail("not found: " + r.path);
                        Transform parent = null;
                        if (!string.IsNullOrEmpty(r.parent))
                        {
                            var p = FindByPath(r.parent);
                            if (p == null) return Fail("parent not found: " + r.parent);
                            parent = p.transform;
                        }
                        Undo.SetTransformParent(go.transform, parent, "Muse set_parent");
                        MarkDirty(go);
                        return Ok("reparented", PathOf(go));
                    }

                case "create_prefab":
                    {
                        var go = FindByPath(r.path);
                        if (go == null) return Fail("not found: " + r.path);
                        if (string.IsNullOrEmpty(r.value) || !r.value.StartsWith("Assets/"))
                            return Fail("value must be an asset path like Assets/Prefabs/Player.prefab");
                        EnsureAssetFolder(Path.GetDirectoryName(r.value).Replace('\\', '/'));
                        var prefab = PrefabUtility.SaveAsPrefabAsset(go, r.value);
                        return prefab != null ? Ok("prefab saved", r.value) : Fail("prefab save failed");
                    }

                case "instantiate_prefab":
                    {
                        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(r.value);
                        if (asset == null) return Fail("prefab asset not found: " + r.value);
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                        if (!string.IsNullOrEmpty(r.name)) go.name = r.name;
                        if (!string.IsNullOrEmpty(r.parent))
                        {
                            var p = FindByPath(r.parent);
                            if (p != null) go.transform.SetParent(p.transform, false);
                        }
                        if (r.hasPosition) go.transform.localPosition = new Vector3(r.x, r.y, r.z);
                        Undo.RegisterCreatedObjectUndo(go, "Muse instantiate_prefab");
                        MarkDirty(go);
                        return Ok("instantiated", PathOf(go));
                    }

                case "set_material":
                    {
                        var go = FindByPath(r.path);
                        if (go == null) return Fail("not found: " + r.path);
                        var renderer = go.GetComponent<Renderer>();
                        if (renderer == null) return Fail("no Renderer on " + r.path);
                        var mat = AssetDatabase.LoadAssetAtPath<Material>(r.value);
                        if (mat == null) return Fail("material not found: " + r.value);
                        Undo.RecordObject(renderer, "Muse set_material");
                        renderer.sharedMaterial = mat;
                        MarkDirty(go);
                        return Ok("material set", r.value);
                    }

                case "save_scene":
                    {
                        bool saved = EditorSceneManager.SaveOpenScenes();
                        return saved ? Ok("scene saved", SceneManager.GetActiveScene().path)
                                     : Fail("scene save returned false (untitled scene?)");
                    }

                case "play":
                    EditorApplication.isPlaying = true;
                    return Ok("play requested");
                case "stop":
                    EditorApplication.isPlaying = false;
                    return Ok("stop requested");
                case "pause":
                    EditorApplication.isPaused = r.flag;
                    return Ok("paused=" + r.flag);

                case "refresh":
                    AssetDatabase.Refresh();
                    return Ok("refresh requested");

                case "git_pull":
                    return CmdGitPull();

                case "debug_action":
                    return CmdDebugAction(r);

                case "console":
                    lock (consoleLock)
                        return Ok("console", string.Join("\n", consoleBuffer.ToArray()));

                default:
                    return Fail("unknown command: " + r.command);
            }
        }

        static BridgeResponse CmdGitPull()
        {
            // Fixed command only: pull the project repository so Muse can
            // apply new scripts without the user running the setup .bat.
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "git",
                Arguments = "pull origin main",
                WorkingDirectory = projectRoot,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            try
            {
                using (var proc = System.Diagnostics.Process.Start(psi))
                {
                    string stdout = proc.StandardOutput.ReadToEnd();
                    string stderr = proc.StandardError.ReadToEnd();
                    if (!proc.WaitForExit(60000))
                    {
                        try { proc.Kill(); } catch { }
                        return Fail("git pull timed out");
                    }
                    AssetDatabase.Refresh();
                    string output = (stdout + stderr).Trim();
                    if (proc.ExitCode != 0)
                        return Fail("git pull failed: " + output);
                    return Ok("git pull done", output);
                }
            }
            catch (Exception e)
            {
                return Fail("git pull error: " + e.Message);
            }
        }

        static BridgeResponse CmdDebugAction(BridgeRequest r)
        {
            // Debug input simulation for Muse playtesting. Dispatches by
            // action name to the game-side KazGame.Core.DebugActions.Execute
            // via reflection (no compile-time dependency on game scripts).
            // Fields: name = action, value = seconds/amount/index as string,
            // x/y/z = direction or world position, flag = option (e.g. equip).
            // Runs on the Editor main thread like every command; the game
            // side only queues timed input overrides, so this never blocks.
            if (string.IsNullOrEmpty(r.name))
                return Fail("debug_action needs name (action), e.g. swing / move_forward / state");
            if (!EditorApplication.isPlaying)
                return Fail("debug_action needs play mode (send play first)");

            Type type = null;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                try { type = asm.GetType("KazGame.Core.DebugActions", false); }
                catch { }
                if (type != null) break;
            }
            if (type == null)
                return Fail("KazGame.Core.DebugActions not found (game scripts compiled?)");

            var method = type.GetMethod("Execute",
                BindingFlags.Public | BindingFlags.Static);
            if (method == null)
                return Fail("DebugActions.Execute not found");

            float value = 0f;
            if (!string.IsNullOrEmpty(r.value))
                float.TryParse(r.value, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out value);

            object result;
            try
            {
                result = method.Invoke(null,
                    new object[] { r.name, value, r.x, r.y, r.z, r.flag });
            }
            catch (TargetInvocationException e)
            {
                var inner = e.InnerException ?? e;
                return Fail("debug_action " + r.name + " threw: " + inner.Message);
            }
            string text = result != null ? result.ToString() : "";
            if (text.StartsWith("ok"))
                return Ok("debug_action " + r.name, text);
            return Fail(text.Length > 0 ? text : "debug_action " + r.name + " failed");
        }

        static BridgeResponse CmdCreate(BridgeRequest r)
        {
            GameObject go;
            string prim = string.IsNullOrEmpty(r.primitive) ? "Empty" : r.primitive;
            if (prim == "Empty")
            {
                go = new GameObject(string.IsNullOrEmpty(r.name) ? "GameObject" : r.name);
            }
            else
            {
                PrimitiveType pt;
                if (!Enum.TryParse(prim, true, out pt))
                    return Fail("unknown primitive: " + prim);
                go = GameObject.CreatePrimitive(pt);
                if (!string.IsNullOrEmpty(r.name)) go.name = r.name;
            }
            if (!string.IsNullOrEmpty(r.parent))
            {
                var p = FindByPath(r.parent);
                if (p == null) { UnityEngine.Object.DestroyImmediate(go); return Fail("parent not found: " + r.parent); }
                go.transform.SetParent(p.transform, false);
            }
            if (r.hasPosition) go.transform.localPosition = new Vector3(r.x, r.y, r.z);
            if (r.hasRotation) go.transform.localEulerAngles = new Vector3(r.rx, r.ry, r.rz);
            if (r.hasScale) go.transform.localScale = new Vector3(r.sx, r.sy, r.sz);
            Undo.RegisterCreatedObjectUndo(go, "Muse create");
            MarkDirty(go);
            return Ok("created", PathOf(go));
        }

        static Type FindComponentType(string typeName)
        {
            Type simpleMatch = null;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = asm.GetTypes(); }
                catch (ReflectionTypeLoadException e) { types = e.Types; }
                catch { continue; }
                foreach (var t in types)
                {
                    if (t == null || t.IsAbstract) continue;
                    if (!typeof(Component).IsAssignableFrom(t)) continue;
                    if (t.FullName == typeName) return t;
                    if (t.Name == typeName && simpleMatch == null) simpleMatch = t;
                }
            }
            return simpleMatch;
        }

        static BridgeResponse CmdAddComponent(BridgeRequest r)
        {
            var go = FindByPath(r.path);
            if (go == null) return Fail("not found: " + r.path);
            var type = FindComponentType(r.type);
            if (type == null)
                return Fail("component type not found (script compiled?): " + r.type);
            var existing = go.GetComponent(type);
            if (existing != null)
                return Ok("already attached", type.FullName);
            var added = Undo.AddComponent(go, type);
            if (added == null) return Fail("AddComponent failed: " + type.FullName);
            MarkDirty(go);
            return Ok("attached", type.FullName + " -> " + PathOf(go));
        }

        static Component FindComponent(GameObject go, string typeName)
        {
            var type = FindComponentType(typeName);
            if (type == null) return null;
            return go.GetComponent(type);
        }

        static BridgeResponse CmdGetComponent(BridgeRequest r)
        {
            var go = FindByPath(r.path);
            if (go == null) return Fail("not found: " + r.path);
            var comp = FindComponent(go, r.type);
            if (comp == null) return Fail("component not found: " + r.type + " on " + r.path);
            var so = new SerializedObject(comp);
            var sb = new StringBuilder();
            var it = so.GetIterator();
            bool enter = true;
            while (it.NextVisible(enter))
            {
                enter = false;
                sb.Append(it.propertyPath).Append(" [").Append(it.propertyType).Append("] = ");
                sb.AppendLine(PropertyValueToString(it));
            }
            return Ok(comp.GetType().FullName, sb.ToString());
        }

        static string PropertyValueToString(SerializedProperty p)
        {
            try
            {
                switch (p.propertyType)
                {
                    case SerializedPropertyType.Integer: return p.intValue.ToString();
                    case SerializedPropertyType.Float: return p.floatValue.ToString("R");
                    case SerializedPropertyType.Boolean: return p.boolValue.ToString();
                    case SerializedPropertyType.String: return p.stringValue;
                    case SerializedPropertyType.Vector3: return p.vector3Value.ToString();
                    case SerializedPropertyType.Vector2: return p.vector2Value.ToString();
                    case SerializedPropertyType.Color: return p.colorValue.ToString();
                    case SerializedPropertyType.Enum:
                        return p.enumValueIndex >= 0 && p.enumValueIndex < p.enumNames.Length
                            ? p.enumNames[p.enumValueIndex] : p.enumValueIndex.ToString();
                    case SerializedPropertyType.ObjectReference:
                        return p.objectReferenceValue != null ? p.objectReferenceValue.name : "null";
                    default: return "(" + p.propertyType + ")";
                }
            }
            catch { return "(unreadable)"; }
        }

        static BridgeResponse CmdSetProperty(BridgeRequest r)
        {
            var go = FindByPath(r.path);
            if (go == null) return Fail("not found: " + r.path);
            var comp = FindComponent(go, r.type);
            if (comp == null) return Fail("component not found: " + r.type + " on " + r.path);
            var so = new SerializedObject(comp);
            var prop = so.FindProperty(r.property);
            if (prop == null)
                return Fail("property not found: " + r.property + " (use get_component to list names)");

            Undo.RecordObject(comp, "Muse set_property");
            string vt = string.IsNullOrEmpty(r.valueType) ? InferValueType(prop) : r.valueType.ToLowerInvariant();
            switch (vt)
            {
                case "float": prop.floatValue = float.Parse(r.value); break;
                case "int": prop.intValue = int.Parse(r.value); break;
                case "bool": prop.boolValue = r.value == "true" || r.value == "1" || r.value == "True"; break;
                case "string": prop.stringValue = r.value; break;
                case "vector3": prop.vector3Value = ParseVector3(r.value); break;
                case "vector2":
                    var v3 = ParseVector3(r.value);
                    prop.vector2Value = new Vector2(v3.x, v3.y);
                    break;
                case "color":
                    var c = ParseVector3(r.value);
                    prop.colorValue = new Color(c.x, c.y, c.z, 1f);
                    break;
                case "enum":
                    {
                        int idx;
                        if (int.TryParse(r.value, out idx)) prop.enumValueIndex = idx;
                        else
                        {
                            idx = Array.IndexOf(prop.enumNames, r.value);
                            if (idx < 0) return Fail("enum value not found: " + r.value +
                                " (options: " + string.Join(",", prop.enumNames) + ")");
                            prop.enumValueIndex = idx;
                        }
                        break;
                    }
                case "object":
                    {
                        UnityEngine.Object obj = null;
                        if (r.value.StartsWith("Assets/"))
                        {
                            obj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(r.value);
                        }
                        else if (!string.IsNullOrEmpty(r.value))
                        {
                            var target = FindByPath(r.value);
                            if (target == null) return Fail("object target not found: " + r.value);
                            obj = target;
                            // If the field expects a Component, hand over that component.
                            var fieldType = GetSerializedFieldType(comp, r.property);
                            if (fieldType != null && typeof(Component).IsAssignableFrom(fieldType))
                            {
                                var tc = target.GetComponent(fieldType);
                                if (tc == null) return Fail("target has no " + fieldType.Name + ": " + r.value);
                                obj = tc;
                            }
                        }
                        prop.objectReferenceValue = obj;
                        break;
                    }
                default:
                    return Fail("unknown valueType: " + vt);
            }
            so.ApplyModifiedProperties();
            MarkDirty(go);
            return Ok("property set", r.property + " = " + PropertyValueToString(prop));
        }

        static string InferValueType(SerializedProperty p)
        {
            switch (p.propertyType)
            {
                case SerializedPropertyType.Float: return "float";
                case SerializedPropertyType.Integer: return "int";
                case SerializedPropertyType.Boolean: return "bool";
                case SerializedPropertyType.String: return "string";
                case SerializedPropertyType.Vector3: return "vector3";
                case SerializedPropertyType.Vector2: return "vector2";
                case SerializedPropertyType.Color: return "color";
                case SerializedPropertyType.Enum: return "enum";
                case SerializedPropertyType.ObjectReference: return "object";
                default: return "";
            }
        }

        static Type GetSerializedFieldType(Component comp, string propertyPath)
        {
            // Only handles a top-level field name (the common case).
            string field = propertyPath.Split('.')[0];
            var t = comp.GetType();
            while (t != null)
            {
                var f = t.GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null) return f.FieldType;
                t = t.BaseType;
            }
            return null;
        }

        static Vector3 ParseVector3(string s)
        {
            var parts = s.Replace("(", "").Replace(")", "").Split(',');
            float x = parts.Length > 0 ? float.Parse(parts[0].Trim()) : 0f;
            float y = parts.Length > 1 ? float.Parse(parts[1].Trim()) : 0f;
            float z = parts.Length > 2 ? float.Parse(parts[2].Trim()) : 0f;
            return new Vector3(x, y, z);
        }

        static void EnsureAssetFolder(string folder)
        {
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureAssetFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        static void MarkDirty(GameObject go)
        {
            EditorUtility.SetDirty(go);
            if (!EditorApplication.isPlaying)
                EditorSceneManager.MarkSceneDirty(go.scene);
        }

        public static GameObject FindByPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            var found = GameObject.Find(path);
            if (found != null) return found;
            // Manual search including inactive objects.
            var parts = path.Split('/');
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name != parts[0]) continue;
                var cur = root.transform;
                bool ok = true;
                for (int i = 1; i < parts.Length; i++)
                {
                    Transform next = null;
                    for (int c = 0; c < cur.childCount; c++)
                    {
                        if (cur.GetChild(c).name == parts[i]) { next = cur.GetChild(c); break; }
                    }
                    if (next == null) { ok = false; break; }
                    cur = next;
                }
                if (ok) return cur.gameObject;
            }
            return null;
        }

        static string PathOf(GameObject go)
        {
            var names = new List<string>();
            var t = go.transform;
            while (t != null) { names.Add(t.name); t = t.parent; }
            names.Reverse();
            return string.Join("/", names.ToArray());
        }

        static string DumpHierarchy()
        {
            var sb = new StringBuilder();
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                DumpNode(root.transform, 0, sb);
            return sb.ToString();
        }

        static void DumpNode(Transform t, int depth, StringBuilder sb)
        {
            sb.Append(' ', depth * 2).Append(t.name);
            if (!t.gameObject.activeSelf) sb.Append(" (inactive)");
            var comps = t.GetComponents<Component>();
            sb.Append("  [");
            for (int i = 0; i < comps.Length; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(comps[i] == null ? "Missing" : comps[i].GetType().Name);
            }
            sb.AppendLine("]");
            for (int i = 0; i < t.childCount; i++)
                DumpNode(t.GetChild(i), depth + 1, sb);
        }
    }

    public class MuseBridgeWindow : EditorWindow
    {
        static MuseBridgeWindow instance;

        [MenuItem("Window/Muse Bridge")]
        public static void Open()
        {
            instance = GetWindow<MuseBridgeWindow>("Muse Bridge");
            instance.minSize = new Vector2(360, 300);
            instance.Show();
        }

        public static void RepaintIfOpen()
        {
            // May be called from the bridge's background thread, where Unity
            // APIs (EditorApplication.delayCall) throw. The window repaints
            // itself via OnInspectorUpdate, so this is best-effort only.
            try
            {
                if (instance != null)
                    EditorApplication.delayCall += () => { if (instance != null) instance.Repaint(); };
            }
            catch { }
        }

        void OnInspectorUpdate() { Repaint(); }

        void OnEnable() { instance = this; }

        void OnGUI()
        {
            EditorGUILayout.LabelField("Muse Unity Bridge", EditorStyles.boldLabel);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Status", MuseBridgeServer.Status);
            EditorGUILayout.LabelField("Allowed IP", string.IsNullOrEmpty(MuseBridgeServer.AllowedIp)
                ? "(none yet)" : MuseBridgeServer.AllowedIp);

            EditorGUILayout.Space();
            bool enabled = EditorGUILayout.Toggle("Enable bridge", MuseBridgeServer.Enabled);
            if (enabled != MuseBridgeServer.Enabled)
            {
                MuseBridgeServer.Enabled = enabled;
                if (enabled) MuseBridgeServer.Start();
                else MuseBridgeServer.Stop();
            }

            int port = EditorGUILayout.IntField("Port", MuseBridgeServer.Port);
            if (port != MuseBridgeServer.Port && port > 0 && port < 65536)
                MuseBridgeServer.Port = port;

            if (!string.IsNullOrEmpty(MuseBridgeServer.PendingIp) &&
                MuseBridgeServer.PendingIp != MuseBridgeServer.AllowedIp)
            {
                EditorGUILayout.Space();
                EditorGUILayout.HelpBox(
                    "Connection request from " + MuseBridgeServer.PendingIp +
                    "\nAccept only if this is Muse connecting via your Tailscale network.",
                    MessageType.Warning);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Accept"))
                {
                    MuseBridgeServer.AllowedIp = MuseBridgeServer.PendingIp;
                    MuseBridgeServer.PendingIp = "";
                }
                if (GUILayout.Button("Reject"))
                {
                    MuseBridgeServer.PendingIp = "";
                }
                EditorGUILayout.EndHorizontal();
            }

            if (!string.IsNullOrEmpty(MuseBridgeServer.AllowedIp))
            {
                EditorGUILayout.Space();
                if (GUILayout.Button("Revoke allowed IP"))
                    MuseBridgeServer.AllowedIp = "";
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Last activity", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(MuseBridgeServer.LastLog, EditorStyles.wordWrappedLabel);
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "Binds only to your Tailscale IP (or loopback if Tailscale is off). " +
                "Turn Enable off when you are not developing with Muse.",
                MessageType.Info);
        }
    }
}
