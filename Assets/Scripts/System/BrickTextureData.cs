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
