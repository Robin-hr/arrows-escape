using ArrowEscape.Core;
using UnityEngine;

namespace ArrowEscape.View
{
    /// <summary>Fits the main camera and refits only when screen geometry changes.</summary>
    public sealed class CameraFitter : MonoBehaviour
    {
        private int boardWidth;
        private int boardHeight;
        private int screenWidth;
        private int screenHeight;
        private Rect safeArea;
        private int insetsVersion;
        private bool missingCameraLogged;
        private int contentWidth, contentHeight;
        private Vector3 contentCenter;
        // Step 16: always the board's solid per-level colour.
        private Color SkinBackground { get { var board = GetComponent<BoardView>(); return board != null ? board.Backdrop : ViewTheme.Background; } }

        /// <summary>Fits the centered board, reserving default margins plus safe-area insets.</summary>
        public void Fit(int width, int height)
        {
            // Frame the level's shape (the cells its arrows occupy), not the empty rest of the grid.
            var board = GetComponent<BoardView>(); Vector3 center = Vector3.zero;
            if (board != null && board.ContentBounds.size.x >= 1 && board.ContentBounds.size.x <= width && board.ContentBounds.size.y <= height)
            { center = board.ContentBounds.center; contentWidth = Mathf.RoundToInt(board.ContentBounds.size.x); contentHeight = Mathf.RoundToInt(board.ContentBounds.size.y); }
            else { contentWidth = width; contentHeight = height; }
            contentCenter = center;
            boardWidth = width;
            boardHeight = height;
            screenWidth = Screen.width;
            screenHeight = Screen.height;
            safeArea = Screen.safeArea;
            insetsVersion = ScreenInsets.Version;
            Rect area = safeArea;
            // Step 19: banner ads count like notch space so the board never hides under them.
            float coverTop = Mathf.Min(ScreenInsets.TopPixels, area.height * 0.25f), coverBottom = Mathf.Min(ScreenInsets.BottomPixels, area.height * 0.25f);
            area = Rect.MinMaxRect(area.xMin, area.yMin + coverBottom, area.xMax, area.yMax - coverTop);
            Camera camera = Camera.main;
            if (camera == null)
            {
                if (!missingCameraLogged)
                    Debug.LogError("ArrowEscape: no Camera.main found. Tag the scene camera MainCamera.", this);
                missingCameraLogged = true;
                return;
            }
            if (screenWidth < 1 || screenHeight < 1) return;
            ScreenFitResult fit = ScreenFit.Compute(contentWidth, contentHeight, (float)screenWidth / screenHeight,
                Margin(ViewTheme.SideMargin, safeArea.xMin / screenWidth),
                Margin(ViewTheme.SideMargin, (screenWidth - safeArea.xMax) / screenWidth),
                Margin(ViewTheme.TopMargin, (screenHeight - area.yMax) / screenHeight),
                Margin(ViewTheme.BottomMargin, area.yMin / screenHeight), ViewTheme.PaddingCells);
            camera.orthographic = true;
            camera.orthographicSize = fit.OrthographicSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = SkinBackground;
            camera.transform.SetPositionAndRotation(new Vector3(fit.CameraX + contentCenter.x, fit.CameraY + contentCenter.y, ViewTheme.CameraZ),
                Quaternion.identity);
            var zoom=GetComponent<BoardZoom>();if(zoom!=null)zoom.ResetFit();
        }

        /// <summary>Applies the dark solid background immediately, silently skipping a missing camera.</summary>
        public void ApplyBackground()
        {
            Camera camera = Camera.main;
            if (camera == null) return;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = SkinBackground;
        }

        private void Update()
        {
            if (boardWidth > 0 && boardHeight > 0 && (Screen.width != screenWidth ||
                Screen.height != screenHeight || Screen.safeArea != safeArea || ScreenInsets.Version != insetsVersion))
                Fit(boardWidth, boardHeight);
        }

        // Keep a usable rectangle even if a device reports unusually large insets.
        private static float Margin(float reserved, float inset) =>
            Mathf.Clamp(reserved + inset, 0, ViewTheme.MaxMargin);
    }
}
