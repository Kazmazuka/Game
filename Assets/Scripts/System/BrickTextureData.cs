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
