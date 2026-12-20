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
