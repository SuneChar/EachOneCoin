using System;
using UnityEngine;
using ZXing.QrCode.Internal;

namespace EachOneCoin.Networking
{
    public static class LanQrCodeTextureBuilder
    {
        public static readonly Color32 InkCharcoal = new Color32(31, 34, 40, 255);
        public static readonly Color32 FinderTopLeftVermilion = new Color32(224, 50, 70, 255);
        public static readonly Color32 FinderTopRightAmber = new Color32(229, 154, 18, 255);
        public static readonly Color32 FinderBottomLeftCobalt = new Color32(28, 94, 227, 255);
        public static readonly Color32 AlignBottomRightEmerald = new Color32(20, 166, 115, 255);
        private static readonly Color32 PureWhite = new Color32(255, 255, 255, 255);

        public static Texture2D BuildFourColorQrTexture(string payload, int targetSize = 256, int quietZoneModules = 2)
        {
            if (string.IsNullOrEmpty(payload))
            {
                throw new ArgumentException("QR payload must not be null or empty.", nameof(payload));
            }

            QRCode qr = Encoder.encode(payload, ErrorCorrectionLevel.M);
            ByteMatrix matrix = qr.Matrix;
            int n = matrix.Width;
            int quiet = Math.Max(0, quietZoneModules);
            int totalModules = n + quiet * 2;
            int clampedTarget = Math.Max(totalModules, targetSize);
            int scale = Math.Max(1, clampedTarget / totalModules);
            int texSize = totalModules * scale;

            Color32[] pixels = new Color32[texSize * texSize];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = PureWhite;
            }

            for (int my = 0; my < n; my++)
            {
                int flippedModuleY = totalModules - 1 - (my + quiet);
                int pyStart = flippedModuleY * scale;

                for (int mx = 0; mx < n; mx++)
                {
                    if (matrix[mx, my] == 0) continue;

                    Color32 moduleColor = ResolveModuleColor(mx, my, n);
                    int pxStart = (mx + quiet) * scale;

                    for (int dy = 0; dy < scale; dy++)
                    {
                        int rowOffset = (pyStart + dy) * texSize + pxStart;
                        for (int dx = 0; dx < scale; dx++)
                        {
                            pixels[rowOffset + dx] = moduleColor;
                        }
                    }
                }
            }

            Texture2D texture = new Texture2D(texSize, texSize, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private static Color32 ResolveModuleColor(int mx, int my, int n)
        {
            // Top-left 3x3 finder core
            if (mx >= 2 && mx <= 4 && my >= 2 && my <= 4)
            {
                return FinderTopLeftVermilion;
            }

            // Top-right 3x3 finder core
            if (mx >= n - 5 && mx <= n - 3 && my >= 2 && my <= 4)
            {
                return FinderTopRightAmber;
            }

            // Bottom-left 3x3 finder core
            if (mx >= 2 && mx <= 4 && my >= n - 5 && my <= n - 3)
            {
                return FinderBottomLeftCobalt;
            }

            // Bottom-right alignment pattern (present for QR Version >= 2, i.e. N >= 25)
            if (n >= 25)
            {
                int alignCenter = n - 7;
                if (Math.Abs(mx - alignCenter) <= 2 && Math.Abs(my - alignCenter) <= 2)
                {
                    return AlignBottomRightEmerald;
                }
            }

            return InkCharcoal;
        }
    }
}
