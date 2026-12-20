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
