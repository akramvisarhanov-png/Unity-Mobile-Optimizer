namespace MobileOptimizer.Editor
{
    // One encoded mip level occupies whole blocks. Even a 1x1 tail needs one block.
    public static class TextureEstimate
    {
        public static long? Bytes(string format, int width, int height, int cap, bool mipmaps)
        {
            int block = 1, bytes;
            switch (format)
            {
                case "ASTC_4x4": case "ASTC_HDR_4x4": block = 4; bytes = 16; break;
                case "ASTC_5x5": case "ASTC_HDR_5x5": block = 5; bytes = 16; break;
                case "ASTC_6x6": case "ASTC_HDR_6x6": block = 6; bytes = 16; break;
                case "ASTC_8x8": case "ASTC_HDR_8x8": block = 8; bytes = 16; break;
                case "ASTC_10x10": case "ASTC_HDR_10x10": block = 10; bytes = 16; break;
                case "ASTC_12x12": case "ASTC_HDR_12x12": block = 12; bytes = 16; break;
                case "ETC_RGB4": case "ETC_RGB4Crunched": case "ETC2_RGB4":
                case "ETC2_RGB4_PUNCHTHROUGH_ALPHA": case "EAC_R": case "EAC_R_SIGNED":
                    block = 4; bytes = 8; break;
                case "ETC2_RGBA8": case "ETC2_RGBA8Crunched": case "EAC_RG": case "EAC_RG_SIGNED":
                    block = 4; bytes = 16; break;
                case "R8": case "Alpha8": bytes = 1; break;
                case "RGBA16": case "ARGB16": case "RGB16": case "R16": case "RHalf":
                case "RG16": bytes = 2; break;
                case "RGB24": bytes = 3; break;
                case "RGBA32": case "ARGB32": case "BGRA32": case "RGHalf": case "RFloat":
                    bytes = 4; break;
                case "RGBAHalf": case "RGFloat": bytes = 8; break;
                case "RGBAFloat": bytes = 16; break;
                default: return null;
            }
            return Metrics.BlockBytes(width, height, cap, mipmaps, block, bytes);
        }
    }
}
