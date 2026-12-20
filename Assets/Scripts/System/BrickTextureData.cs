using System;
using UnityEngine;

namespace KazGame.Core
{
    /// <summary>
    /// レンガタイル (Assets/Images/Backgrounds/IMG_1867.png, 32x32) を
    /// 実行時に読めるよう埋め込んだもの。画像を差し替えたら再生成すること。
    /// </summary>
    public static class BrickTextureData
    {
        private const string PngBase64 =
            "iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAAAXNSR0IArs4c6QAAAERlWElmTU0AKgAAAAgAAYdpAAQAAAABAAAAGgAAAAAAA6ABAAMAAAABAAEAAKACAAQAAAABAAAAIKADAAQAAAABAAAAIAAAAACshmLzAAAEB0lEQVRYCX2XTUtbURCGTyQkFG0WWfkDsnKfXVpsUwgV2p/eLkSRVhBRJLhQiAklgWrznPjcTs69cRb3Y96ZOXPmnTM3aY3HX1663U5aLpdptXxOyvveOx8zVr0UD91ut4aje5r9yZbEIXYUcAR9e7X8myaT47RYLNL+/n66vb1N8/k8GxwcHKTLy8s1Psn44+PjFobRzx+n6fP4Y/YlBjZR9EdHbMT4PLe56Khzv99HnVarVZW9GEkhnU4n4+zQxNVzx9eFjC9u/IeHh9TudPdqWeMcxczVubjvJU5gBSpMHp2xiUEirZOTkxeNm+5yCRb7QtuSX/XyjL9+pS02mYLBYKBf5nw4HFacxvJiBKfHx9s9UzmvH+iJb9+/bvWUOLs+Pz9PxqdyOQEMABGztKyUTyzi6EvM8mInznP0551N3d/fZ32VAADcURaco0RO0ZucgcVpUMotvisGOL74tcbj8XoO1M+yzswGGlVOqZDP2MQe0YckrKQ6784a+2I9B57TaDTMeOSbI8SO4JQ5gDTNiqfZVZ4D4Pgj7NAjOJ1OK84z+Ir7XFFQcuZZZfcurA3lA5dzE5c6cUpMJcRdVOp4r80BQYNTIRc2AHdxEiw5F3NoRdz49k3VAwaHU4IqJCBfEbMPyp7Qr+le9gtxMwVHR0e5IzdO08ZzDqeDwebbEM8xPvLNjss5AR4rAK4/WG5CHuScpoFzBEdL1sQ5NuD6Unp26eyPPYGtZacnmAPIHmWQMxSUVM5dHH20iTsCK8WF0RvDxdFdXFxw28yB8lsQOY2cZ4/XS+yLqC+fd/ljZw+1MWJ2Ix43y0PW19fX6zkx2vo2YKsNsz1+G8CoEH1xeJhSOQek1YrkYyhnOFM+y0ZTsVvEskecILs4jz0T/XOw9UV8j1I4wQTlm0TokcipNu6A97u7O9W1Owk2xXeN1ofRp5d4zongO/1QSsk/C2gfbfXFnrminz3W6/XSbDb7PwdwZle/f13VOLVrsYHTyDm9YDWa5kCJn52dbfm3yZ5yyLuzn7Jb+njOScKesR/ESYQdNuGWXH9sbm5uUjVzMTCQC2OMgMUAERdjcWd/E+4GoSLitd+EchS5lc+czCunObNwITAS+eadOFHidwZ9/hZETlF6Vtkds9s5AIZ4JHmO/wt4RyLu7N8gm98MEc8JRM4wtFx+ZMrvuTYkyI5KXP+mRSm/OLTlBCInOkXOY8bi3pkjTbgnA7u38GoOvMWz/BIscujZRo9EvqPdBq1fST5XwP8FlJxzHv8relx059vgf0VKH/H4ewF7JyBzxBNiz4DjmxPgRV54RqBFajyekZZdOFWwJ7Ap4zJ3xMGqBDzHBCg5iws3cR5xki/92UC0YTra4P8A8FW6SyK2zIkAAAAASUVORK5CYII=";

        public static Texture2D Create()
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(Convert.FromBase64String(PngBase64));
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }
    }
}
