using System;
using UnityEngine;

namespace KazGame.Weapons
{
    /// <summary>
    /// 素材担当の剣画像 (Assets/Images/Weapons/IMG_1866.png, 32x32) を
    /// 実行時に読めるよう埋め込んだもの。画像を差し替えたら再生成すること。
    /// </summary>
    public static class SwordTextureData
    {
        private const string PngBase64 =
            "iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAAAXNSR0IArs4c6QAAAERlWElmTU0AKgAAAAgAAYdpAAQAAAABAAAAGgAAAAAAA6ABAAMAAAABAAEAAKACAAQAAAABAAAAIKADAAQAAAABAAAAIAAAAACshmLzAAACKElEQVRYCcWXMWsCMRTHc9WqcCAIDm4OXXXyK7jUoVNHwQ/l6CQ4OBe0H0Tp7uYgCMqBWuTKP/R/Tc54nsmdzfJyZ/J+7/2TvJye+Kc2GAxCoL1H8wluNptitVo9LgCCkXCj0RDr9VqMx2OvmLcCvV4vrFarEgMwGuBsT+zkYQkvl8uiXq8LWDZkj35uCqhwZA748XiU2cOy5bIJb8Gn02nEzXwJbsF3ux2TlzaKRHtr+ZAGPp/PNab2YMmV02zgmJhJALbwTAJwgTsHYIIHQSA2m408cthw8TUHVG3Wp0CFs8jgfN8DRyAXhajf78tbilFOJpOLfUI4xpiKTJrM6V9zrsJrtZocs91uhRoE4Syvvu+Le2UnHNa4BAACzMbAVDgyB9xGdvqF1RRQf0AfYCpxOBzEfr+XNZ2yu2ROllEB/qgqUalUJNxlw9GvahMV4EAoUSgUog2XReb0nagAB+UFh/9EBV5brfDZ80SpVJKxvHS78j7nF85wOEyczwSS7FUF4nA4wafU+XyO/PF0RC8sOsYMTPDT6SQ+Fgs5Pn46RqOR0U+aeC4UABwTKTv6gH+HfwWSpwO1AqfDRQktAGbuKx+PhH8ul1qWanVEkLYtCoDweOZwHIcTRiX4bGO1yygOh+zX4IC5SM9gZQD418Ly+jWbyTXHgCQ4HcC6LIcMgHBcLMHvN3sauAuYCRTf2u0QVys2G855GjAnZ2LfO50QQWTizMLJDx0qm8O6bMF7AAAAAElFTkSuQmCC";

        public static Texture2D Create()
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(Convert.FromBase64String(PngBase64));
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }
    }
}
