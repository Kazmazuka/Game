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
