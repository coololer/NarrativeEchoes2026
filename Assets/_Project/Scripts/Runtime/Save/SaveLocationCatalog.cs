namespace NarrativeEchoes.Save
{
    /// <summary>
    /// 把存档里玩家已有的坐标换算成地点名称与记忆肖像 ID，供存档槽位展示。
    /// 纯展示映射，不修改存档结构；坐标常量与 TestPlayground 暮色回声庭的布景位置对应。
    /// </summary>
    public static class SaveLocationCatalog
    {
        private const float LandmarkRadius = 2.8f;
        private const float CoreStartZ = 30f;
        private const float TreeCourtStartZ = 20f;
        private const float EntranceEndZ = 2.2f;

        public static void Describe(float x, float z, out string locationText, out string portraitId)
        {
            if (IsNear(x, z, -3f, 4.5f))
            {
                locationText = "守门者之龛";
                portraitId = "yan";
                return;
            }

            if (IsNear(x, z, 3f, 4.5f))
            {
                locationText = "司火者之龛";
                portraitId = "zhuo";
                return;
            }

            if (IsNear(x, z, -6f, 9f))
            {
                locationText = "听水者之龛";
                portraitId = "lan";
                return;
            }

            if (IsNear(x, z, 6f, 9f))
            {
                locationText = "小回声之龛";
                portraitId = "ya";
                return;
            }

            if (IsNear(x, z, 5f, -1f))
            {
                locationText = "入口回廊";
                portraitId = "plain";
                return;
            }

            if (IsNear(x, z, 0f, 12.4f))
            {
                locationText = "遗迹门厅";
                portraitId = "plain";
                return;
            }

            if (z >= CoreStartZ)
            {
                locationText = "北端核心";
                portraitId = "core";
                return;
            }

            if (z >= TreeCourtStartZ)
            {
                locationText = "回响树庭";
                portraitId = "plain";
                return;
            }

            if (z <= EntranceEndZ)
            {
                locationText = "南侧入口";
                portraitId = "plain";
                return;
            }

            locationText = "温室中庭";
            portraitId = "plain";
        }

        private static bool IsNear(float x, float z, float centerX, float centerZ)
        {
            float dx = x - centerX;
            float dz = z - centerZ;
            return dx * dx + dz * dz <= LandmarkRadius * LandmarkRadius;
        }
    }
}
