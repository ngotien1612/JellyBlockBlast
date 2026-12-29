using UnityEngine;
using UnityEngine.UI;

namespace JellyBlockBlast.UI
{
    /// <summary>
    /// Centralized lazy-cached provider for kid-friendly rounded bilingual (EN + VI) Google Fonts:
    /// - DisplayFont: Baloo 2 ExtraBold (fallback Baloo 2 Bold) for titles, buttons, numbers, badges, popups.
    /// - BodyFont: Nunito Bold (fallback Nunito ExtraBold) for instructions, quest rows, sub-labels, settings.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class UIFontProvider
    {
        private static Font _displayFont;
        private static Font _bodyFont;

        public static Font DisplayFont
        {
            get
            {
                if (_displayFont == null)
                {
                    _displayFont = Resources.Load<Font>("Fonts/Baloo2-ExtraBold");
                    if (_displayFont == null)
                    {
                        _displayFont = Resources.Load<Font>("Fonts/Baloo2-Bold");
                    }
                    if (_displayFont == null)
                    {
                        _displayFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    }
                }
                return _displayFont;
            }
        }

        public static Font BodyFont
        {
            get
            {
                if (_bodyFont == null)
                {
                    _bodyFont = Resources.Load<Font>("Fonts/Nunito-Bold");
                    if (_bodyFont == null)
                    {
                        _bodyFont = Resources.Load<Font>("Fonts/Nunito-ExtraBold");
                    }
                    if (_bodyFont == null)
                    {
                        _bodyFont = DisplayFont;
                    }
                }
                return _bodyFont;
            }
        }

        /// <summary>
        /// Applies DisplayFont or BodyFont to a Legacy UI Text component and ensures stacked Vietnamese
        /// diacritics (Ắ, Ặ, Ể, Ỗ, ƯỢ, Đ) never clip vertically inside single-line pills or headers.
        /// </summary>
        public static void ApplyToText(Text txt, bool isDisplay, bool allowVerticalOverflow = true)
        {
            if (txt == null) return;
            txt.font = isDisplay ? DisplayFont : BodyFont;
            if (allowVerticalOverflow)
            {
                txt.verticalOverflow = VerticalWrapMode.Overflow;
            }
        }
    }
}