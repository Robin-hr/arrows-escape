namespace ArrowEscape.Core
{
    /// <summary>
    /// Screen pixels covered by banner ads (Step 19). The safe-area panels and the board camera treat them like
    /// extra notch space, so no button or arrow ever sits under a banner. Both are zero when no banner shows.
    /// </summary>
    public static class ScreenInsets
    {
        /// <summary>Pixels covered at the top of the screen.</summary>
        public static float TopPixels { get; private set; }
        /// <summary>Pixels covered at the bottom of the screen.</summary>
        public static float BottomPixels { get; private set; }
        /// <summary>Bumps on every change so layouts know when to refit.</summary>
        public static int Version { get; private set; }

        /// <summary>Sets both insets (negative and NaN values count as zero).</summary>
        public static void Set(float top, float bottom)
        {
            top = top > 0 ? top : 0; bottom = bottom > 0 ? bottom : 0;
            if (top == TopPixels && bottom == BottomPixels) return;
            TopPixels = top; BottomPixels = bottom; Version++;
        }
    }
}
