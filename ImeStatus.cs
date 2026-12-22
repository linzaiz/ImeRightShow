using System;
using System.Globalization;

namespace ImeRightShow
{
    internal enum ImeDisplayKind
    {
        Unknown,
        ChineseNative,
        ChineseEnglishMode,
        EnglishMode,
        JapaneseNative,
        KoreanNative,
        Other
    }

    internal sealed class ImeStatus
    {
        internal ImeStatus(
            ImeDisplayKind kind,
            string text,
            string description,
            int languageId,
            int? conversionMode)
        {
            Kind = kind;
            Text = text;
            Description = description;
            LanguageId = languageId;
            ConversionMode = conversionMode;
        }

        internal ImeDisplayKind Kind { get; }

        internal string Text { get; }

        internal string Description { get; }

        internal int LanguageId { get; }

        internal int? ConversionMode { get; }

        internal bool HasSameDisplay(ImeStatus other)
        {
            return Kind == other.Kind && Text == other.Text && Description == other.Description;
        }

        public override string ToString()
        {
            string conversion = ConversionMode.HasValue
                ? "0x" + ConversionMode.Value.ToString("X8")
                : "n/a";
            return string.Format(
                CultureInfo.InvariantCulture,
                "Text={0}, Kind={1}, Lang=0x{2:X4}, Conversion={3}, Description={4}",
                Text,
                Kind,
                LanguageId,
                conversion,
                Description);
        }
    }

    internal static class ImeStatusDetector
    {
        internal static ImeStatus GetCurrent()
        {
            IntPtr foreground = NativeMethods.GetForegroundWindow();
            if (foreground == IntPtr.Zero)
            {
                return new ImeStatus(ImeDisplayKind.Unknown, "?", "没有前台窗口", 0, null);
            }

            uint threadId = NativeMethods.GetWindowThreadProcessId(foreground, out _);
            IntPtr layout = NativeMethods.GetKeyboardLayout(threadId);
            int languageId = (int)((long)layout & 0xFFFF);
            int primaryLanguage = languageId & 0x03FF;

            int? conversion = TryGetConversionMode(foreground);
            string description = GetLayoutDescription(languageId);

            if (primaryLanguage == NativeMethods.LangChinese)
            {
                bool native = conversion.HasValue
                    ? (conversion.Value & NativeMethods.ImeCmodeNative) != 0
                    : IsKnownChineseImeLayout(layout);

                return native
                    ? new ImeStatus(ImeDisplayKind.ChineseNative, "中", description + " - 中文输入法（中文）", languageId, conversion)
                    : new ImeStatus(ImeDisplayKind.ChineseEnglishMode, "英", description + " - 中文输入法（英文模式）", languageId, conversion);
            }

            if (primaryLanguage == NativeMethods.LangJapanese)
            {
                bool native = conversion.HasValue && (conversion.Value & NativeMethods.ImeCmodeNative) != 0;
                return native
                    ? new ImeStatus(ImeDisplayKind.JapaneseNative, "あ", description + " - 日文输入", languageId, conversion)
                    : new ImeStatus(ImeDisplayKind.Other, "A", description + " - 英文输入", languageId, conversion);
            }

            if (primaryLanguage == NativeMethods.LangKorean)
            {
                bool native = conversion.HasValue && (conversion.Value & NativeMethods.ImeCmodeNative) != 0;
                return native
                    ? new ImeStatus(ImeDisplayKind.KoreanNative, "한", description + " - 韩文输入", languageId, conversion)
                    : new ImeStatus(ImeDisplayKind.Other, "A", description + " - 英文输入", languageId, conversion);
            }

            if (primaryLanguage == 0x09)
            {
                return new ImeStatus(ImeDisplayKind.EnglishMode, "A", description + " - 英文键盘", languageId, conversion);
            }

            return new ImeStatus(ImeDisplayKind.Other, "A", description, languageId, conversion);
        }

        private static int? TryGetConversionMode(IntPtr foreground)
        {
            try
            {
                IntPtr imeWindow = NativeMethods.ImmGetDefaultIMEWnd(foreground);
                if (imeWindow != IntPtr.Zero)
                {
                    IntPtr sendResult = NativeMethods.SendMessageTimeout(
                        imeWindow,
                        NativeMethods.WmImeControl,
                        new IntPtr(NativeMethods.ImcGetConversionMode),
                        IntPtr.Zero,
                        NativeMethods.SmtoAbortIfHung,
                        60,
                        out IntPtr conversion);

                    if (sendResult != IntPtr.Zero)
                    {
                        return unchecked((int)(conversion.ToInt64() & 0xFFFFFFFF));
                    }
                }

                IntPtr context = NativeMethods.ImmGetContext(foreground);
                if (context != IntPtr.Zero)
                {
                    try
                    {
                        if (NativeMethods.ImmGetConversionStatus(context, out int contextConversion, out _))
                        {
                            return contextConversion;
                        }
                    }
                    finally
                    {
                        NativeMethods.ImmReleaseContext(foreground, context);
                    }
                }
            }
            catch
            {
                // A foreground application can deny IME queries while it is changing state.
            }

            return null;
        }

        private static bool IsKnownChineseImeLayout(IntPtr layout)
        {
            long value = layout.ToInt64();
            int lowWord = (int)(value & 0xFFFF);
            int highWord = (int)((value >> 16) & 0xFFFF);
            return lowWord == 0x0804 || lowWord == 0x0404 || highWord == 0x0804 || highWord == 0x0404;
        }

        private static string GetLayoutDescription(int languageId)
        {
            if (languageId == 0)
            {
                return "未知键盘布局";
            }

            try
            {
                return new CultureInfo(languageId).DisplayName;
            }
            catch
            {
                return "键盘布局 0x" + languageId.ToString("X4");
            }
        }
    }
}
