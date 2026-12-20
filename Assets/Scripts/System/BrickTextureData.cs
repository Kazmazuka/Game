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

        // 3枚のタイルから切り出したレンガ（正常80%・ひび15%・穴5%）で組んだ固定の壁テクスチャ
        private const string FixedWallPngBase64 = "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";

        public static Texture2D CreateComposite(int countX, int countY, int seed)
        {
            return Load(FixedWallPngBase64);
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
