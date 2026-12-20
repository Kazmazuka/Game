using UnityEngine;

namespace KazGame.Core
{
    /// <summary>
    /// 協力者素材 brick_tile_a/b/c.png（32x32 レンガ、ひび・欠けのバリエーション3種）を埋め込んだもの。
    /// 壁全体分を合成して、同じパターンの繰り返しに見えないようにする。
    /// </summary>
    public static class BrickTextureData
    {
        private static readonly string[] Base64Pngs =
        {
            // brick_tile_a
            "iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAAAXNSR0IArs4c6QAAAERlWElmTU0AKgAAAAgAAYdpAAQAAAABAAAA" +
            "GgAAAAAAA6ABAAMAAAABAAEAAKACAAQAAAABAAAAIKADAAQAAAABAAAAIAAAAACshmLzAAADpUlEQVRYCcWXQUscQRCFZ2XYJbjZ" +
            "gyd/gDfJIQFvm2CyB4mQ/PTkEBQPQhBFxIPCqoTdQxK/jt/wth1z1AKdnn5V1dX1qmp0sL+//6cJuZn/6t5eT151axeLxcLlynM0" +
            "GpV37LWrddHRvzotVjs7O836+npzd3dXnmdnZ53z4+PjZnd3txdD6fu3H82Xr5978eFw2BweHnb+9Xt7e1v8j8fjpjVKwevr6wZD" +
            "RZz9Glsul6oVDBxJe9653OXlZdnHZmNjg+2GdUtaNCy797+urq5clqfB6VicG5BK8TRShz1wbNnDJgMfvJ9+LDUgJxh4a9a1EHCN" +
            "19z24fhhH92U9u27N01yAud7e3uFUzKTGIZw/mn2oauZOnvao2tm9MHexcVFVxPUXCnC5MTodUzKEFJI6sgUnOpcWsA8CMfag+sf" +
            "CvSvfQkgOeEwQdaIh/97e4wn37SZh6OvbwMhA4kPnnsOmAEv8yJzgMOh68XmgHQQyLPPAQvS2hjMZrOVb8Fy8bsZjta6fq1711lO" +
            "9AqdUXMrhj/EOYM9/pV2e3u7rOWEPmcOIPltsMVu5j/LHACnHRG6Rjz7vIAPuOv621KKMDkhOg+mXfgRN23OAdtJ3D4X91DwFPwj" +
            "BN4K6pyUeXAaiRNgPSfEHFqJ699ZAVUZePkWJCcE0MeXM7yuiQyyXtf1Yq3oC7xls+97D6dbW+MGzvx7wZvJNzeuOSUI9VinPe8I" +
            "n2aErJQaSE5MGe1iapNT8GwlboF90qYP0469h+JTnAusyQkOBIjOw1nnjXivRU7Z14eHs3d0dMSj+ztD3+iWOZCcZD0Uq/tfWRfu" +
            "9T3rHk+dPMMa4/ItPW96iPrk5KSZTqfd9570IerwN17WDBgZoi42N1e/92Lc1IwwR9K+xdi0wYmTy7QnNTh5ivOsGQ/mqYg7Z6yZ" +
            "MhOTE9KTnOrAG/B+fn7u9qMnAZo1Qfx7Bnvpv8yB5EQjnzX/HKC+OjzhE0GfW2rn3JhMJs18Pu//vyA5wYlVy5rZnji1YDb65kCN" +
            "HxwcrNhbL/jGvq05Acg+5z37nHoRJxBu2IdnysH5OT09LYdqj04ZRMkJB6Yx74mLUfXc4CmcQNGFCuwtdPT1wbqbA8mtfBblB05Z" +
            "p+AYSb55x08KeIrzwL0yB2xFImN2OwdUsiV5z/8L+nBnv1iOcfbE2YeW1sMB/cjURmCmlBvVeKYX3cQz/dYMOl6q1AAbyYsg+7WQ" +
            "wj7czkD/fzj2WVN/AaYgvCdk2jQmAAAAAElFTkSuQmCC",
            // brick_tile_b
            "iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAAAXNSR0IArs4c6QAAAERlWElmTU0AKgAAAAgAAYdpAAQAAAABAAAA" +
            "GgAAAAAAA6ABAAMAAAABAAEAAKACAAQAAAABAAAAIKADAAQAAAABAAAAIAAAAACshmLzAAAEwklEQVRYCZWX3WujRRSHp0lIatqm" +
            "a68El5WF9KYKelMQjEt3IwQL+jf55yh4p+Cd4uKCV7qilKKFpbRC6S4tTZstiXTr+0z6vHvythU8MO98nI+ZOb9zziRz/f4nl61W" +
            "M43H4zQZv0rSUucNh5lXTiqDVqt1jc/a6fA8S2IH25HgQ6w3JuOL9OL5QeTn8XB4kvu3776VBoNBGo1G6fj4OJ2dneX1xcXF3P/6" +
            "y+/pUf9BWlhYKGUy4+qzs7OT9Znu7+/nVW0waeSVq0+7PT3ZZHKRms16ovf0bA65cbPZLPiTxA3ZXOOsQ/DcyMOzDn9lZYVhOjo6" +
            "So1mq5Yn8ePm9JDGlXFz51U+hiWg8PCscTDIg8xtbm5e5pVbPmIJO8aF4nrIub04o69eVRaZDEG321Uvgdn6+nqJaXQvQvA3NjYy" +
            "3t9+8136qPdhqcuAmPjs808zv6rLrbe2trL9qe67Kfv/yU8/J5unxK24jh5Fm3w3Rw8efSR1b+JzsIePHmSd+urq6hf/TMbp4mKK" +
            "xPKdTmq329FWOjk5Sefn57kxnp+fT/fu3c0b37//Tvrh+8fp/Q/ey/PR6DQ1Gq9jG7nHPz7JfGwQmPDr9XpaXl5Kc/1+v6gD13PZ" +
            "E1AbCFQxxQOOkYkxos5NuS/PWmNcFHXgVer11jM/YsZJSTkwpQ5ApJMyptjp8FmyZmSh4hPn1BFjSn7Mmuwr8IQIKDADH3OV27sx" +
            "uNLAHL4ppeHb6oiHVg59qcYGRrKbw8R4boWHDCiV5NP/3zri5tQKWhkDGgfTaBSIxCvyjINqTGjnpr4aL9jNEPy9//otADPzPLoO" +
            "zLvdxZk6IZbGAzET6wT6kHKMY51hXjMqxY9FMIdQNI9/e/pHXuMTD2Y8GDPc0tqPPg0ZmgdF//DwMH315depgRuMWg6BS8EcQomA" +
            "JM+NE9bjjZhXSX3WsQHF92F7eztxIWrHtbcgYhoxz1auPjEu4np1fJs+csZQAyFqN2S64R6IU+/u7hZ1ojfzNsBThtoeYwhepGod" +
            "EBI9ktOQjWFU042gMkbgUy/owQ7CCBeokvFkDx89GgSkxAww1HCF0Zq5xccCA37EiJjGQuUN1KFnQ9rLl+Pcs8YBq/axY1zNfdx7" +
            "eBnzHCXnxEOVqvizgfJRVl3kqSvqGWOdTqcI/uG0DqytrZUv2l9/PpupAxiNUXtwcDDDJxb0xk11AL6vJS6/8+bSjH6N0yNAukGc" +
            "1jwGa3BDET49JF9MwZNGnnPDyNc2uqYyfBoXyz9IYIC7xaSKuXwNyOcwvhl4AQ9Aka+uFwSKyL+1DkRsxRPjYso4EutQxJt5NUvi" +
            "OwP/2lvAokSFJI+tA67reub8XrCSyqd3zTogL5Zx1mZ+k5tGMGIOq8TG1gDeCCjeqKqvDfRxOw0bpDeNmJk5QLZYfFCMuRxvDKbx" +
            "d4MlVV316KWo75qZU9aB/8JZfFGON2Y91oCId5Rz02rP4XMM+L8Al5Dng8FGThNcR7rs7e2VurwNL55PX0sWxVqBiDn6QMarZ4b4" +
            "XxJ5bJcQ+GxqCLxQpieHSVGNKCPGnc5yXmKOF8Qc/Vg/gA6PyUepPIB5jAExE29zGYUq5myKFzwMMlGfOYdgc+xAVEe8zZ7/Amr6" +
            "sqwmZM6pAAAAAElFTkSuQmCC",
            // brick_tile_c
            "iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAAAXNSR0IArs4c6QAAAERlWElmTU0AKgAAAAgAAYdpAAQAAAABAAAA" +
            "GgAAAAAAA6ABAAMAAAABAAEAAKACAAQAAAABAAAAIKADAAQAAAABAAAAIAAAAACshmLzAAAE2ElEQVRYCXWXXUuUQRTHZ3cfX9rV" +
            "tbwpSAyhIjUqAiFoC9OLJaE+kx+moKC7gu6KJKGrXijECyFEA7FQXHeVXdhqf2f9j2en7cA8M8+cl5k5/3POPE/uXuXBn9Ch0fIZ" +
            "OqNms6nhP/3Q0FBI+cwd1o5NFjv9+DCZR9ZTduXqlL2PjIxYv7GxEarVamg0GmF/fz/U6/Ue/qePX8PC4v1QKpWijDcofea2t7eN" +
            "JRu87OzshLm5uaifsbAX0O5ZHNLGBgcHQ6vVMk+xuIwzD8GTHW2eefjj4+MMw97eXvSO9DMY6SbEhAdp8e7b6cn0jmERUGjzzLEx" +
            "SBvBA56fW1pashgwqc5DWPLu40J8eUjv6oUt+tJLZfvFj3nAY+Ldi3EwnZ+fN7xfvXwd7lbuaE3riYlHjx8aP9Xl1Gtra4Z5V3c2" +
            "6gIXns9rl7gd19CjqCa+Fl99/8F49J6k24/Pxh4s3A/wxCcuWKMwPT29XCwWva1wcHAQjo+PrTEeHh4Ok5MTpjA1dSm8fbMSbt66" +
            "bu+NxmHIMnOk2UBu5d2q8bHBSeEXCoUwNjYaZmaumRyx0W63Q25xcbEnBlrN32FwKB/zFQ8IXzR9jJilzqNf7ouHPUhxgT72Rdns" +
            "bBcXYQKm1AGIdBKuSrHD2vdQqx1I33r/fnHiQsxzCfms8jGF7QxMwEe5yu60MLjSwAq+UkqGi8VuVWu12h2ZQofftjzXpiWHvifs" +
            "Q2wsY3FIxnGZFjbGyUN87z7xtTg95E+sxVUrgBT7ELwcd4E3ygb64aU4SGPCLP3nkcaLYkW24GdMKs+968D88uURqwOqEzqZ4oE8" +
            "TjFlL5JjDF/6vEO7u7vW4xULR4+J8vTL528mxMNvTPGgmOEU6ONWFqYhQ9NG0WfR589e9GyOA2QpJsQEee4rnj9R3JUbCFOmWBgS" +
            "5ozX19cDB6J2QMSTNml1wGPi48GkUXBxobl+fZrjXsavoRjj8Bk57zHZ3NwMlUol3te4D5IMtf3H9o633TNO64AgkUeoIz7m8t69" +
            "YKLKxTz1nx7sIIykkc286oF65tCTbSAlZoBBdQbYsGtBGHO8gx/uEabEgQqVToBxEQvSjo6acRNsUF6THHZ8XHn7Vgc8JlJSn+LP" +
            "ApKXDD14QshzSumpbpTL5U4Jr8XvQtmxa8xjghEftXzBeD6xIG/0qwPwdVvi8rPnRnv0nz55xhJG3CH5FBNwQ5F0pId8nvMOnjTy" +
            "nBN6PotLV6kMn8bBFCfqLQY8JmCOInEhA+KzOPM0vIAHIM+XbrxjTu4WEzx5+LiJdUCYICM8GQtTxp6YhzzevGPHE/yUvM3czRu3" +
            "ez5I0jxGWenEmO8Ff/8z50n6mvNlnLn07sgLC/UISYmFVQOABvInQkd6fow+sNCwobKruwE78GIdQNnnsj8xmKoWoKiSyhiSHr3I" +
            "62tOmQNE4mPbYsBjgoLwZexPzLyvAR5vL4deP2LzPr6QyZisVrvf/biOdNna2or63A2/fna/YJhM8feYo49bufWUIfqXRBfb8oT4" +
            "MUSFCT35T55LCGVIeJfLY/EdLwhzFlcNQADo8Jj4zGGTpmu7cOH8xHKp1P0155tedYBvdojyeVjr/iEPDGSBVq834mby+ayzwKk+" +
            "3//8O/BvAMacmP8O/WsoIHX//AXRrsOgMAgH5QAAAABJRU5ErkJggg=="
        };

        public static Texture2D Create()
        {
            return Load(Base64Pngs[2]);
        }

        /// <summary>
        /// countX x countY タイル分を、レンガ1個（8x4px）ごとに3種からランダム合成したテクスチャ。
        /// 同じ段（行）同士で差し替えるので目地の位置は崩れず、ひび・欠けだけが不規則になる。
        /// </summary>
        public static Texture2D CreateComposite(int countX, int countY, int seed)
        {
            var tiles = new Color32[Base64Pngs.Length][];
            int tileW = 0, tileH = 0;
            for (int i = 0; i < Base64Pngs.Length; i++)
            {
                Texture2D t = Load(Base64Pngs[i]);
                tileW = t.width; tileH = t.height;
                tiles[i] = t.GetPixels32();
                Object.Destroy(t);
            }

            const int brickW = 8;
            const int brickH = 4;
            int w = tileW * countX;
            int h = tileH * countY;
            var dst = new Color32[w * h];
            var rng = new System.Random(seed);

            for (int by = 0; by < h / brickH; by++)
            {
                int rowInTile = (by * brickH) % tileH;
                for (int bx = 0; bx < w / brickW; bx++)
                {
                    // 正常70% / ひび割れ20% / 穴あき10% で種類を決めてから、その種類のレンガを選ぶ
                    int roll = rng.Next(100);
                    int wantKind = roll < 80 ? 0 : (roll < 95 ? 1 : 2);
                    Color32[] src = null;
                    int srcBx = 0;
                    for (int attempt = 0; attempt < 40; attempt++)
                    {
                        Color32[] cand = tiles[rng.Next(tiles.Length)];
                        int candBx = rng.Next(tileW / brickW);
                        if (ClassifyBrick(cand, tileW, candBx * brickW, rowInTile, brickW, brickH) == wantKind)
                        {
                            src = cand;
                            srcBx = candBx;
                            break;
                        }
                    }
                    if (src == null)
                    {
                        src = tiles[rng.Next(tiles.Length)];
                        srcBx = rng.Next(tileW / brickW);
                    }
                    bool flipX = false;
                    int rowOffset = ((rowInTile / brickH) % 2 == 0) ? 4 : 0;
                    for (int y = 0; y < brickH; y++)
                    {
                        for (int x = 0; x < brickW; x++)
                        {
                            int sx = (srcBx * brickW + rowOffset + (flipX ? brickW - 1 - x : x)) % tileW;
                            int sy = rowInTile + y;
                            dst[(by * brickH + y) * w + bx * brickW + x] = src[sy * tileW + sx];
                        }
                    }
                }
            }

            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            texture.SetPixels32(dst);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.Apply(false, false);
            return texture;
        }

        // 0=正常 1=ひび割れ 2=穴あき
        private static int ClassifyBrick(Color32[] pixels, int tileW, int startX, int startY, int brickW, int brickH)
        {
            int sum = 0;
            int dark = 0;
            for (int y = 0; y < brickH; y++)
            {
                for (int x = 0; x < brickW; x++)
                {
                    int r = pixels[(startY + y) * tileW + startX + x].r;
                    sum += r;
                    if (r < 60) dark++;
                }
            }
            if (sum / (brickW * brickH) < 70 || dark >= 4) return 2;
            if (dark >= 2) return 1;
            return 0;
        }

        private static bool IsHoleBrick(Color32[] pixels, int tileW, int startX, int startY, int brickW, int brickH)
        {
            int sum = 0;
            for (int y = 0; y < brickH; y++)
            {
                for (int x = 0; x < brickW; x++)
                {
                    sum += pixels[(startY + y) * tileW + startX + x].r;
                }
            }
            return sum / (brickW * brickH) < 70;
        }

        private static Texture2D Load(string base64)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(System.Convert.FromBase64String(base64));
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Repeat;
            return texture;
        }
    }
}
