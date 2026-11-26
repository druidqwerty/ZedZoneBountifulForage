using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ZedZone.BountifulForage
{
    public class BountifulForageUI : MonoBehaviour
    {
        public BountifulForageUI(IntPtr ptr) : base(ptr) { }

        private const float WinWidth = 468f;
        private const float WinHeight = 602f;
        private const float HeaderHeight = 34f;

        public static bool IsMenuOpen { get; private set; }
        public static Rect CurrentWindowRect => _windowRect;
        public static float CurrentUiScale => GetUiScale();
        public static int LastUiErrorCount => _uiErrorCount;

        private static float GetUiScale()
        {
            float s = Screen.height / 1080f;
            if (s < 0.85f) s = 0.85f;
            if (s > 1.75f) s = 1.75f;
            return s;
        }

        private static float ScaledScreenWidth => Screen.width / GetUiScale();
        private static float ScaledScreenHeight => Screen.height / GetUiScale();

        private static Rect _windowRect = new Rect(40f, 80f, WinWidth, WinHeight);
        private static bool _windowPosInitialized;
        private static bool _isDragging;
        private static Vector2 _dragOffset;
        private static int _activeSliderId;
        private static bool _pointerCapturedUntilRelease;
        private static bool _configDirty;
        private static float _lastConfigSaveTime;
        private static int _uiErrorCount;

        private static bool _stylesReady;
        private static Font _interfaceFont;
        private static Texture2D _texBg;
        private static Texture2D _texHeader;
        private static Texture2D _texCard;
        private static Texture2D _texGuardCard;
        private static Texture2D _texBorder;
        private static Texture2D _texGuardBorder;
        private static Texture2D _texBtn;
        private static Texture2D _texBtnHover;
        private static Texture2D _texBtnActive;

        private static GUIStyle _titleStyle;
        private static GUIStyle _sectionStyle;
        private static GUIStyle _labelStyle;
        private static GUIStyle _mutedStyle;
        private static GUIStyle _valueStyle;
        private static GUIStyle _guardStyle;
        private static GUIStyle _btnStyle;
        private static GUIStyle _btnActiveStyle;
        private static GUIStyle _toggleStyle;

        public static void SetMenuOpen(bool open)
        {
            if (IsMenuOpen == open) return;
            IsMenuOpen = open;
            if (!open)
            {
                _isDragging = false;
                _activeSliderId = 0;
                if (Input.GetMouseButton(0) || Input.GetMouseButton(1))
                    _pointerCapturedUntilRelease = true;
                if (_configDirty)
                {
                    BountifulForageConfig.SaveSafe();
                    _configDirty = false;
                }
            }
            else
            {
                EnsureWindowOnScreen();
            }
        }

        public static bool IsPointerOverWindow()
        {
            if (!IsMenuOpen) return false;
            float scale = GetUiScale();
            Vector2 guiPos = new Vector2(Input.mousePosition.x / scale, (Screen.height - Input.mousePosition.y) / scale);
            return _windowRect.Contains(guiPos);
        }

        public static bool ShouldBlockPlayerMouse()
        {
            if (_pointerCapturedUntilRelease) return true;
            if (!IsMenuOpen) return false;
            if (_isDragging || _activeSliderId != 0) return true;
            return IsPointerOverWindow();
        }

        private void Update()
        {
            try
            {
                if (_pointerCapturedUntilRelease && !Input.GetMouseButton(0) && !Input.GetMouseButton(1))
                {
                    _pointerCapturedUntilRelease = false;
                    _activeSliderId = 0;
                    _isDragging = false;
                }

                if (_configDirty && Time.unscaledTime - _lastConfigSaveTime >= 0.6f)
                {
                    BountifulForageConfig.SaveSafe();
                    _configDirty = false;
                }

                if (!BountifulForageRuntimeGate.IsGameplayWorldReady())
                {
                    if (IsMenuOpen)
                        SetMenuOpen(false);
                    return;
                }

                if (BountifulForageRuntimeGate.IsTypingInChatSafe())
                    return;

                KeyCode hotkey = BountifulForageConfig.MenuHotkey != null ? BountifulForageConfig.MenuHotkey.Value : KeyCode.F11;
                if (hotkey != KeyCode.None && Input.GetKeyDown(hotkey))
                {
                    SetMenuOpen(!IsMenuOpen);
                }
                else if (IsMenuOpen && Input.GetKeyDown(KeyCode.Escape))
                {
                    SetMenuOpen(false);
                }
            }
            catch (Exception ex)
            {
                _uiErrorCount++;
                BountifulForagePlugin.LogOnce("BountifulForageUI.Update", ex);
            }
        }

        private void OnGUI()
        {
            Matrix4x4 prevMatrix = GUI.matrix;
            try
            {
                if (!IsMenuOpen)
                    return;

                if (!BountifulForageRuntimeGate.IsGameplayWorldReady())
                    return;

                EnsureStyles();
                float scale = GetUiScale();
                GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

                DrawSettingsWindow();
            }
            catch (Exception ex)
            {
                _uiErrorCount++;
                BountifulForagePlugin.LogOnce("BountifulForageUI.OnGUI", ex);
            }
            finally
            {
                GUI.matrix = prevMatrix;
            }
        }

        private static void DrawSettingsWindow()
        {
            EnsureWindowOnScreen();

            Event ev = Event.current;
            Rect headerRect = new Rect(_windowRect.x, _windowRect.y, _windowRect.width, HeaderHeight);

            if (ev != null)
            {
                if (ev.type == EventType.MouseDown && ev.button == 0)
                {
                    if (_windowRect.Contains(ev.mousePosition))
                        _pointerCapturedUntilRelease = true;

                    Rect dragZone = new Rect(_windowRect.x, _windowRect.y, _windowRect.width - 134f, HeaderHeight);
                    if (dragZone.Contains(ev.mousePosition))
                    {
                        _isDragging = true;
                        _dragOffset = ev.mousePosition - new Vector2(_windowRect.x, _windowRect.y);
                        ev.Use();
                    }
                }
                else if (ev.type == EventType.MouseDrag && _isDragging)
                {
                    _windowRect.x = Mathf.Clamp(ev.mousePosition.x - _dragOffset.x, 4f, Mathf.Max(4f, ScaledScreenWidth - _windowRect.width - 4f));
                    _windowRect.y = Mathf.Clamp(ev.mousePosition.y - _dragOffset.y, 4f, Mathf.Max(4f, ScaledScreenHeight - _windowRect.height - 4f));
                    SaveWindowPos();
                    ev.Use();
                }
                else if (ev.type == EventType.MouseUp && _isDragging)
                {
                    _isDragging = false;
                    SaveWindowPos();
                    ev.Use();
                }
            }

            // Background & frame
            GUI.DrawTexture(_windowRect, _texBg);
            GUI.DrawTexture(headerRect, _texHeader);
            DrawRectBorder(_windowRect, _texBorder);

            float x = _windowRect.x + 14f;
            float w = _windowRect.width - 28f;
            float y = _windowRect.y;

            // Header title, language buttons, close button
            GUI.Label(new Rect(x, y + 6f, w - 126f, 22f), BountifulForageLocalization.T("title"), _titleStyle);

            float btnX = _windowRect.xMax - 128f;
            DrawLangButton(new Rect(btnX, y + 5f, 30f, 24f), "RU", "ru");
            DrawLangButton(new Rect(btnX + 33f, y + 5f, 30f, 24f), "EN", "en");
            DrawLangButton(new Rect(btnX + 66f, y + 5f, 30f, 24f), "ZH", "zh");
            if (GUI.Button(new Rect(btnX + 99f, y + 5f, 24f, 24f), "X", _btnStyle))
            {
                SetMenuOpen(false);
                return;
            }

            y += HeaderHeight + 10f;

            // Master toggle
            bool enabled = BountifulForageConfig.Enabled.Value;
            bool newEnabled = DrawToggleRow(new Rect(x, y, w, 24f), BountifulForageLocalization.T("enabled"), enabled);
            if (newEnabled != enabled)
            {
                BountifulForageConfig.Enabled.Value = newEnabled;
                MarkDirty();
            }
            y += 28f;

            // Status / last forage card
            Rect statusCard = new Rect(x, y, w, 66f);
            GUI.DrawTexture(statusCard, _texCard);
            DrawRectBorder(statusCard, _texBorder);

            float sx = statusCard.x + 10f;
            float sy = statusCard.y + 5f;
            float sw = statusCard.width - 20f;
            GUI.Label(new Rect(sx, sy, sw * 0.62f, 18f), BountifulForageLocalization.T("status_box"), _sectionStyle);
            GUI.Label(new Rect(sx + sw * 0.62f, sy, sw * 0.38f, 18f),
                $"{BountifulForageLocalization.T("session_stats")}: {BountifulForageRules.TotalForageEvents}",
                _mutedStyle);
            sy += 21f;
            GUI.Label(new Rect(sx, sy, sw, 34f), FormatLastHarvestLine(), _labelStyle);
            y += 74f;

            // Quick presets row
            GUI.Label(new Rect(x, y, w, 18f), BountifulForageLocalization.T("presets"), _sectionStyle);
            y += 20f;
            float gap = 5f;
            float pbw = (w - gap * 4f) / 5f;
            DrawPresetButton(new Rect(x + (pbw + gap) * 0f, y, pbw, 25f), BountifulForageLocalization.T("preset_vanilla"), 1, 1);
            DrawPresetButton(new Rect(x + (pbw + gap) * 1f, y, pbw, 25f), BountifulForageLocalization.T("preset_modest"), 2, 4);
            DrawPresetButton(new Rect(x + (pbw + gap) * 2f, y, pbw, 25f), BountifulForageLocalization.T("preset_default"), 3, 7);
            DrawPresetButton(new Rect(x + (pbw + gap) * 3f, y, pbw, 25f), BountifulForageLocalization.T("preset_rich"), 5, 10);
            DrawPresetButton(new Rect(x + (pbw + gap) * 4f, y, pbw, 25f), BountifulForageLocalization.T("preset_generous"), 8, 15);
            y += 33f;

            // Category 1: Berries
            y = DrawCategoryCard(
                x, y, w,
                BountifulForageLocalization.T("cat_berries"),
                BountifulForageConfig.EnableBerries,
                BountifulForageConfig.BerriesMin,
                BountifulForageConfig.BerriesMax,
                sliderIdMin: 10,
                sliderIdMax: 11,
                extraHint: null);

            // Category 2: Wild Herbs & Ramie
            y = DrawCategoryCard(
                x, y, w,
                BountifulForageLocalization.T("cat_herbs"),
                BountifulForageConfig.EnableHerbs,
                BountifulForageConfig.HerbsMin,
                BountifulForageConfig.HerbsMax,
                sliderIdMin: 20,
                sliderIdMax: 21,
                extraHint: null);

            // Category 3: Regular Bushes + Chopping toggle
            y = DrawCategoryCard(
                x, y, w,
                BountifulForageLocalization.T("cat_bushes"),
                BountifulForageConfig.EnableBushes,
                BountifulForageConfig.BushMin,
                BountifulForageConfig.BushMax,
                sliderIdMin: 30,
                sliderIdMax: 31,
                extraHint: BountifulForageLocalization.T("per_resource_hint"),
                extraToggle: BountifulForageConfig.ApplyToBushChopping,
                extraToggleLabel: BountifulForageLocalization.T("opt_bush_chop"));

            // Radiant Fruit immutable protection banner
            Rect guardRect = new Rect(x, y, w, 26f);
            GUI.DrawTexture(guardRect, _texGuardCard);
            DrawRectBorder(guardRect, _texGuardBorder);
            GUI.Label(new Rect(guardRect.x + 10f, guardRect.y + 3f, guardRect.width - 20f, 20f),
                BountifulForageLocalization.T("radiant_guard"), _guardStyle);

            // Footer bar
            float footerY = _windowRect.yMax - 36f;
            KeyCode hk = BountifulForageConfig.MenuHotkey != null ? BountifulForageConfig.MenuHotkey.Value : KeyCode.F11;
            GUI.Label(new Rect(x, footerY + 4f, 160f, 22f), $"{BountifulForageLocalization.T("hotkey_hint")}: {hk}", _mutedStyle);

            if (GUI.Button(new Rect(_windowRect.xMax - 222f, footerY, 122f, 26f), BountifulForageLocalization.T("reset"), _btnStyle))
            {
                BountifulForageConfig.ResetToDefaults();
                _configDirty = false;
            }
            if (GUI.Button(new Rect(_windowRect.xMax - 94f, footerY, 80f, 26f), BountifulForageLocalization.T("close"), _btnStyle))
            {
                SetMenuOpen(false);
            }
        }

        private static string FormatLastHarvestLine()
        {
            var rec = BountifulForageRules.LastRecord;
            if (rec == null)
                return $"{BountifulForageLocalization.T("last_forage")}: {BountifulForageLocalization.T("last_none")}";

            string objName = BountifulForageLocalization.FormatObjectName(rec.AttrId);
            if (rec.Category == ForageCategory.ProtectedRadiantFruit)
                return $"{BountifulForageLocalization.T("last_forage")}: {objName} ×1 ({BountifulForageLocalization.T("protected_tag")})";

            var parts = new List<string>();
            if (rec.ItemCounts != null)
            {
                foreach (var kv in rec.ItemCounts)
                    parts.Add($"{BountifulForageLocalization.FormatItemShort(kv.Key)} ×{kv.Value}");
            }
            string detail = parts.Count > 0 ? string.Join(", ", parts) : $"{rec.TotalItems} {BountifulForageLocalization.T("unit_pcs")}";
            return $"{BountifulForageLocalization.T("last_forage")}: {objName} → {detail}";
        }

        private static float DrawCategoryCard(
            float x,
            float y,
            float w,
            string title,
            ConfigEntry<bool> toggleEntry,
            ConfigEntry<int> minEntry,
            ConfigEntry<int> maxEntry,
            int sliderIdMin,
            int sliderIdMax,
            string extraHint,
            ConfigEntry<bool> extraToggle = null,
            string extraToggleLabel = null)
        {
            float cardH = 82f;
            if (!string.IsNullOrEmpty(extraHint)) cardH += 18f;
            if (extraToggle != null) cardH += 22f;

            Rect card = new Rect(x, y, w, cardH);
            GUI.DrawTexture(card, _texCard);
            DrawRectBorder(card, _texBorder);

            float cx = card.x + 10f;
            float cw = card.width - 20f;
            float cy = card.y + 6f;

            bool catOn = toggleEntry.Value;
            int curMin = BountifulForageRules.ClampCount(minEntry.Value);
            int curMax = BountifulForageRules.ClampCount(maxEntry.Value);
            if (curMin > curMax) curMax = curMin;

            bool newOn = DrawToggleRow(new Rect(cx, cy, cw - 72f, 20f), title, catOn);
            if (newOn != catOn)
            {
                toggleEntry.Value = newOn;
                MarkDirty();
            }

            GUI.Label(new Rect(cx + cw - 70f, cy, 70f, 20f), $"{curMin}–{curMax} {BountifulForageLocalization.T("unit_pcs")}", _valueStyle);
            cy += 23f;

            // Min row
            GUI.Label(new Rect(cx, cy, 44f, 20f), $"{BountifulForageLocalization.T("min_label")}:", _mutedStyle);
            int nextMin = DrawIntSlider(sliderIdMin, new Rect(cx + 46f, cy, cw - 46f, 20f), curMin, BountifulForageRules.MinYieldLimit, BountifulForageRules.MaxYieldLimit);
            if (nextMin != curMin)
            {
                minEntry.Value = nextMin;
                if (maxEntry.Value < nextMin)
                    maxEntry.Value = nextMin;
                MarkDirty();
            }
            cy += 23f;

            // Max row
            GUI.Label(new Rect(cx, cy, 44f, 20f), $"{BountifulForageLocalization.T("max_label")}:", _mutedStyle);
            int nextMax = DrawIntSlider(sliderIdMax, new Rect(cx + 46f, cy, cw - 46f, 20f), curMax, BountifulForageRules.MinYieldLimit, BountifulForageRules.MaxYieldLimit);
            if (nextMax != curMax)
            {
                maxEntry.Value = nextMax;
                if (minEntry.Value > nextMax)
                    minEntry.Value = nextMax;
                MarkDirty();
            }
            cy += 24f;

            if (!string.IsNullOrEmpty(extraHint))
            {
                GUI.Label(new Rect(cx, cy, cw, 18f), extraHint, _mutedStyle);
                cy += 18f;
            }

            if (extraToggle != null && !string.IsNullOrEmpty(extraToggleLabel))
            {
                bool curExtra = extraToggle.Value;
                bool nextExtra = DrawToggleRow(new Rect(cx + 6f, cy, cw - 6f, 20f), extraToggleLabel, curExtra);
                if (nextExtra != curExtra)
                {
                    extraToggle.Value = nextExtra;
                    MarkDirty();
                }
            }

            return y + cardH + 7f;
        }

        private static int DrawIntSlider(int sliderId, Rect rect, int value, int min, int max)
        {
            float btnW = 22f;
            float valW = 28f;
            float gap = 5f;
            Rect minusRect = new Rect(rect.x, rect.y, btnW, rect.height);
            Rect plusRect = new Rect(rect.xMax - valW - gap - btnW, rect.y, btnW, rect.height);
            Rect valRect = new Rect(rect.xMax - valW, rect.y, valW, rect.height);
            Rect trackOuter = new Rect(minusRect.xMax + gap, rect.y, Mathf.Max(20f, plusRect.x - minusRect.xMax - gap * 2f), rect.height);

            if (GUI.Button(minusRect, "-", _btnStyle))
                value = Mathf.Clamp(value - 1, min, max);
            if (GUI.Button(plusRect, "+", _btnStyle))
                value = Mathf.Clamp(value + 1, min, max);

            Event ev = Event.current;
            if (ev != null)
            {
                if (ev.type == EventType.MouseDown && ev.button == 0 && trackOuter.Contains(ev.mousePosition))
                {
                    _activeSliderId = sliderId;
                    _pointerCapturedUntilRelease = true;
                    float t = Mathf.Clamp01((ev.mousePosition.x - trackOuter.x) / trackOuter.width);
                    value = Mathf.RoundToInt(Mathf.Lerp(min, max, t));
                    ev.Use();
                }
                else if (ev.type == EventType.MouseDrag && _activeSliderId == sliderId)
                {
                    float t = Mathf.Clamp01((ev.mousePosition.x - trackOuter.x) / trackOuter.width);
                    value = Mathf.RoundToInt(Mathf.Lerp(min, max, t));
                    ev.Use();
                }
                else if (ev.type == EventType.MouseUp && _activeSliderId == sliderId)
                {
                    _activeSliderId = 0;
                    ev.Use();
                }
            }

            value = Mathf.Clamp(value, min, max);
            float norm = max > min ? Mathf.Clamp01((float)(value - min) / (max - min)) : 0f;
            float barH = 7f;
            float barY = trackOuter.y + (trackOuter.height - barH) * 0.5f;
            Rect trackBar = new Rect(trackOuter.x, barY, trackOuter.width, barH);
            Rect fillBar = new Rect(trackOuter.x, barY, trackOuter.width * norm, barH);

            GUI.DrawTexture(trackBar, _texBg);
            if (fillBar.width > 1f)
                GUI.DrawTexture(fillBar, _texBtnActive);
            DrawRectBorder(trackBar, _texBorder);

            float thumbW = 9f;
            float thumbH = 15f;
            float thumbX = Mathf.Clamp(trackOuter.x + trackOuter.width * norm - thumbW * 0.5f, trackOuter.x, trackOuter.xMax - thumbW);
            Rect thumbRect = new Rect(thumbX, trackOuter.y + (trackOuter.height - thumbH) * 0.5f, thumbW, thumbH);
            GUI.DrawTexture(thumbRect, _texBtnHover);
            DrawRectBorder(thumbRect, _texBorder);

            GUI.Label(valRect, value.ToString(), _valueStyle);
            return value;
        }

        private static bool DrawToggleRow(Rect rect, string label, bool value)
        {
            string prefix = value ? "[x] " : "[ ] ";
            if (GUI.Button(rect, prefix + label, _toggleStyle))
                return !value;
            return value;
        }

        private static void DrawPresetButton(Rect rect, string label, int min, int max)
        {
            bool active =
                BountifulForageConfig.BerriesMin.Value == min && BountifulForageConfig.BerriesMax.Value == max &&
                BountifulForageConfig.HerbsMin.Value == min && BountifulForageConfig.HerbsMax.Value == max &&
                BountifulForageConfig.BushMin.Value == min && BountifulForageConfig.BushMax.Value == max;
            if (GUI.Button(rect, label, active ? _btnActiveStyle : _btnStyle))
            {
                BountifulForageConfig.ApplyPreset(min, max);
                _configDirty = false;
            }
        }

        private static void DrawLangButton(Rect rect, string caption, string code)
        {
            bool active = (code == "ru" && BountifulForageLocalization.CurrentLang == UiLang.Ru)
                || (code == "en" && BountifulForageLocalization.CurrentLang == UiLang.En)
                || (code == "zh" && BountifulForageLocalization.CurrentLang == UiLang.Zh);
            if (GUI.Button(rect, caption, active ? _btnActiveStyle : _btnStyle))
            {
                BountifulForageConfig.Language.Value = code;
                MarkDirty();
            }
        }

        private static void MarkDirty()
        {
            _configDirty = true;
            _lastConfigSaveTime = Time.unscaledTime;
        }

        private static void EnsureWindowOnScreen()
        {
            if (!_windowPosInitialized)
            {
                _windowPosInitialized = true;
                float sx = BountifulForageConfig.WindowX != null ? BountifulForageConfig.WindowX.Value : -1f;
                float sy = BountifulForageConfig.WindowY != null ? BountifulForageConfig.WindowY.Value : -1f;
                if (sx >= 0f && sy >= 0f)
                {
                    _windowRect.x = sx;
                    _windowRect.y = sy;
                }
                else
                {
                    _windowRect.x = Mathf.Max(20f, (ScaledScreenWidth - WinWidth) * 0.5f);
                    _windowRect.y = Mathf.Max(20f, (ScaledScreenHeight - WinHeight) * 0.5f);
                }
            }

            _windowRect.width = WinWidth;
            _windowRect.height = WinHeight;
            _windowRect.x = Mathf.Clamp(_windowRect.x, 4f, Mathf.Max(4f, ScaledScreenWidth - WinWidth - 4f));
            _windowRect.y = Mathf.Clamp(_windowRect.y, 4f, Mathf.Max(4f, ScaledScreenHeight - WinHeight - 4f));
        }

        private static void SaveWindowPos()
        {
            if (BountifulForageConfig.WindowX != null) BountifulForageConfig.WindowX.Value = Mathf.Round(_windowRect.x);
            if (BountifulForageConfig.WindowY != null) BountifulForageConfig.WindowY.Value = Mathf.Round(_windowRect.y);
            MarkDirty();
        }

        private static void DrawRectBorder(Rect r, Texture2D tex)
        {
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1f), tex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 1f, r.width, 1f), tex);
            GUI.DrawTexture(new Rect(r.x, r.y, 1f, r.height), tex);
            GUI.DrawTexture(new Rect(r.xMax - 1f, r.y, 1f, r.height), tex);
        }

        private static Texture2D MakeSolidTex(Color c)
        {
            var tex = new Texture2D(1, 1);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.SetPixel(0, 0, c);
            tex.Apply();
            return tex;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static Font GetInterfaceFont()
        {
            if (_interfaceFont != null && _interfaceFont.Pointer != IntPtr.Zero)
                return _interfaceFont;

            try
            {
                var chain = new Il2CppStringArray(new[]
                {
                    "Microsoft YaHei",
                    "Microsoft YaHei UI",
                    "SimSun",
                    "Noto Sans CJK SC",
                    "Segoe UI",
                    "Arial"
                });
                var combined = new Font(IL2CPP.il2cpp_object_new(Il2CppClassPointerStore<Font>.NativeClassPtr));
                Font.Internal_CreateDynamicFont(combined, chain, 14);
                combined.hideFlags = HideFlags.HideAndDontSave;
                if (combined.HasCharacter('A') && combined.HasCharacter('Я'))
                {
                    _interfaceFont = combined;
                    return _interfaceFont;
                }
            }
            catch { }

            string[] candidates =
            {
                "Microsoft YaHei",
                "Microsoft YaHei UI",
                "SimSun",
                "Noto Sans CJK SC",
                "Segoe UI",
                "Arial"
            };

            Font latinFallback = null;
            for (int i = 0; i < candidates.Length; i++)
            {
                try
                {
                    var names = new Il2CppStringArray(new[] { candidates[i] });
                    var candidate = new Font(IL2CPP.il2cpp_object_new(Il2CppClassPointerStore<Font>.NativeClassPtr));
                    Font.Internal_CreateDynamicFont(candidate, names, 14);
                    candidate.hideFlags = HideFlags.HideAndDontSave;
                    if (!candidate.HasCharacter('A') || !candidate.HasCharacter('Я'))
                        continue;

                    if (latinFallback == null)
                        latinFallback = candidate;

                    if (candidate.HasCharacter('浆') && candidate.HasCharacter('果'))
                    {
                        _interfaceFont = candidate;
                        return _interfaceFont;
                    }
                }
                catch { }
            }

            _interfaceFont = latinFallback != null ? latinFallback : GUI.skin.font;
            return _interfaceFont;
        }

        private static void EnsureStyles()
        {
            if (_stylesReady && _texBg != null) return;

            _texBg = MakeSolidTex(new Color(0.08f, 0.10f, 0.11f, 0.95f));
            _texHeader = MakeSolidTex(new Color(0.11f, 0.18f, 0.15f, 0.98f));
            _texCard = MakeSolidTex(new Color(0.11f, 0.14f, 0.15f, 0.92f));
            _texGuardCard = MakeSolidTex(new Color(0.14f, 0.17f, 0.10f, 0.95f));
            _texBorder = MakeSolidTex(new Color(0.28f, 0.39f, 0.35f, 0.90f));
            _texGuardBorder = MakeSolidTex(new Color(0.62f, 0.54f, 0.24f, 0.92f));
            _texBtn = MakeSolidTex(new Color(0.16f, 0.22f, 0.23f, 0.95f));
            _texBtnHover = MakeSolidTex(new Color(0.22f, 0.33f, 0.32f, 0.98f));
            _texBtnActive = MakeSolidTex(new Color(0.18f, 0.50f, 0.34f, 0.98f));

            Font font = GetInterfaceFont();

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                wordWrap = false,
                alignment = TextAnchor.MiddleLeft
            };
            _titleStyle.normal.textColor = new Color(0.93f, 0.97f, 0.95f, 1f);

            _sectionStyle = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            _sectionStyle.normal.textColor = new Color(0.56f, 0.86f, 0.70f, 1f);

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 12,
                wordWrap = true,
                alignment = TextAnchor.MiddleLeft
            };
            _labelStyle.normal.textColor = new Color(0.90f, 0.94f, 0.93f, 1f);

            _mutedStyle = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 11,
                alignment = TextAnchor.MiddleLeft
            };
            _mutedStyle.normal.textColor = new Color(0.68f, 0.75f, 0.74f, 1f);

            _valueStyle = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight
            };
            _valueStyle.normal.textColor = new Color(0.96f, 0.88f, 0.52f, 1f);

            _guardStyle = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            _guardStyle.normal.textColor = new Color(0.96f, 0.86f, 0.44f, 1f);

            _btnStyle = new GUIStyle(GUI.skin.button)
            {
                font = font,
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter
            };
            _btnStyle.normal.background = _texBtn;
            _btnStyle.hover.background = _texBtnHover;
            _btnStyle.active.background = _texBtnActive;
            _btnStyle.normal.textColor = new Color(0.92f, 0.96f, 0.95f, 1f);
            _btnStyle.hover.textColor = Color.white;
            _btnStyle.active.textColor = Color.white;

            _btnActiveStyle = new GUIStyle(_btnStyle);
            _btnActiveStyle.normal.background = _texBtnActive;
            _btnActiveStyle.hover.background = _texBtnActive;
            _btnActiveStyle.fontStyle = FontStyle.Bold;

            _toggleStyle = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft
            };
            _toggleStyle.normal.textColor = new Color(0.92f, 0.96f, 0.95f, 1f);
            _toggleStyle.hover.textColor = new Color(0.60f, 0.94f, 0.76f, 1f);

            _stylesReady = true;
        }
    }
}
