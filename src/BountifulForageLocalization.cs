using System;
using System.Globalization;
using UnityEngine;

namespace ZedZone.BountifulForage
{
    public enum UiLang
    {
        En,
        Ru,
        Zh
    }

    public static class BountifulForageLocalization
    {
        public static UiLang CurrentLang
        {
            get
            {
                string cfg = BountifulForageConfig.Language != null ? BountifulForageConfig.Language.Value : "auto";
                if (string.Equals(cfg, "ru", StringComparison.OrdinalIgnoreCase)) return UiLang.Ru;
                if (string.Equals(cfg, "zh", StringComparison.OrdinalIgnoreCase)) return UiLang.Zh;
                if (string.Equals(cfg, "en", StringComparison.OrdinalIgnoreCase)) return UiLang.En;
                return DetectAutoLanguage();
            }
        }

        private static UiLang DetectAutoLanguage()
        {
            try
            {
                var sysLang = Application.systemLanguage;
                if (sysLang == SystemLanguage.Russian || sysLang == SystemLanguage.Ukrainian || sysLang == SystemLanguage.Belarusian)
                    return UiLang.Ru;
                if (sysLang == SystemLanguage.Chinese || sysLang == SystemLanguage.ChineseSimplified || sysLang == SystemLanguage.ChineseTraditional)
                    return UiLang.Zh;
            }
            catch { }

            try
            {
                string two = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                if (string.Equals(two, "ru", StringComparison.OrdinalIgnoreCase)) return UiLang.Ru;
                if (string.Equals(two, "zh", StringComparison.OrdinalIgnoreCase)) return UiLang.Zh;
            }
            catch { }

            return UiLang.En;
        }

        public static string T(string key)
        {
            switch (CurrentLang)
            {
                case UiLang.Ru: return GetRu(key);
                case UiLang.Zh: return GetZh(key);
                default: return GetEn(key);
            }
        }

        public static string FormatObjectName(int attrId)
        {
            switch (attrId)
            {
                case BountifulForageRules.AttrIdBush: return T("obj_bush");
                case BountifulForageRules.AttrIdRamie: return T("obj_ramie");
                case BountifulForageRules.AttrIdCranberry: return T("obj_cranberry");
                case BountifulForageRules.AttrIdBlueberry: return T("obj_blueberry");
                case BountifulForageRules.AttrIdPrunella: return T("obj_prunella");
                case BountifulForageRules.AttrIdRadiantFruit: return T("obj_radiant");
                default: return $"#{attrId}";
            }
        }

        public static string FormatItemShort(int itemId)
        {
            switch (itemId)
            {
                case BountifulForageRules.ItemIdWood: return T("item_wood");
                case BountifulForageRules.ItemIdTwig: return T("item_twig");
                case BountifulForageRules.ItemIdPlantFibre: return T("item_fibre");
                case BountifulForageRules.ItemIdCranberries: return T("item_cranberry");
                case BountifulForageRules.ItemIdBlueberry: return T("item_blueberry");
                case BountifulForageRules.ItemIdPrunella: return T("item_prunella");
                case BountifulForageRules.ItemIdRadiantFruit: return T("item_radiant");
                default: return $"#{itemId}";
            }
        }

        private static string GetRu(string key)
        {
            switch (key)
            {
                case "title": return "Bountiful Forage — Ягоды и кусты";
                case "enabled": return "Включить мод";
                case "status_box": return "Статус и последний сбор";
                case "last_forage": return "Последний сбор";
                case "last_none": return "ещё не было";
                case "session_stats": return "Сборов за сессию";
                case "radiant_guard": return "Сияющий плод (ID 1000): всегда 1 шт. (защищено)";
                case "protected_tag": return "защищено (ваниль)";
                case "presets": return "Пресеты для всех категорий";
                case "preset_vanilla": return "1 (Ваниль)";
                case "preset_modest": return "2–4";
                case "preset_default": return "3–7";
                case "preset_rich": return "5–10";
                case "preset_generous": return "8–15";
                case "cat_berries": return "Кусты ягод (Клюква, Черника)";
                case "cat_herbs": return "Травяные кусты (Черноголовка, Рами)";
                case "cat_bushes": return "Обычные кусты (Дерево, Ветки, Волокна)";
                case "opt_bush_chop": return "Применять также при рубке куста топором";
                case "min_label": return "Мин";
                case "max_label": return "Макс";
                case "per_resource_hint": return "На куст: рандом отдельно для дерева, веток и волокон";
                case "reset": return "Сбросить (3–7)";
                case "close": return "Закрыть";
                case "hotkey_hint": return "Клавиша меню";
                case "unit_pcs": return "шт.";
                case "obj_bush": return "Куст";
                case "obj_ramie": return "Рами";
                case "obj_cranberry": return "Клюква";
                case "obj_blueberry": return "Черника";
                case "obj_prunella": return "Черноголовка";
                case "obj_radiant": return "Сияющий плод";
                case "item_wood": return "Дерево";
                case "item_twig": return "Ветки";
                case "item_fibre": return "Волокна";
                case "item_cranberry": return "Клюква";
                case "item_blueberry": return "Черника";
                case "item_prunella": return "Черноголовка";
                case "item_radiant": return "Сияющий плод";
                default: return key;
            }
        }

        private static string GetEn(string key)
        {
            switch (key)
            {
                case "title": return "Bountiful Forage — Bushes & Berries";
                case "enabled": return "Enable Mod";
                case "status_box": return "Live Status & Last Harvest";
                case "last_forage": return "Last harvest";
                case "last_none": return "none yet";
                case "session_stats": return "Harvests this session";
                case "radiant_guard": return "Radiant Fruit (ID 1000): always 1 (protected)";
                case "protected_tag": return "protected (vanilla)";
                case "presets": return "Quick Presets (All Categories)";
                case "preset_vanilla": return "1 (Vanilla)";
                case "preset_modest": return "2–4";
                case "preset_default": return "3–7";
                case "preset_rich": return "5–10";
                case "preset_generous": return "8–15";
                case "cat_berries": return "Berry Bushes (Cranberry, Blueberry)";
                case "cat_herbs": return "Wild Herbs (Prunella, Ramie)";
                case "cat_bushes": return "Regular Bushes (Wood, Twigs, Fibre)";
                case "opt_bush_chop": return "Also apply when chopping bushes";
                case "min_label": return "Min";
                case "max_label": return "Max";
                case "per_resource_hint": return "Bush rolls Min–Max independently for wood, twigs & fibre";
                case "reset": return "Reset (3–7)";
                case "close": return "Close";
                case "hotkey_hint": return "Menu Hotkey";
                case "unit_pcs": return "pcs";
                case "obj_bush": return "Bush";
                case "obj_ramie": return "Ramie";
                case "obj_cranberry": return "Cranberry";
                case "obj_blueberry": return "Blueberry";
                case "obj_prunella": return "Prunella";
                case "obj_radiant": return "Radiant Fruit";
                case "item_wood": return "Wood";
                case "item_twig": return "Twig";
                case "item_fibre": return "Fibre";
                case "item_cranberry": return "Cranberry";
                case "item_blueberry": return "Blueberry";
                case "item_prunella": return "Prunella";
                case "item_radiant": return "Radiant Fruit";
                default: return key;
            }
        }

        private static string GetZh(string key)
        {
            switch (key)
            {
                case "title": return "Bountiful Forage — 浆果与灌木采集";
                case "enabled": return "启用模组";
                case "status_box": return "实时状态与最近采集";
                case "last_forage": return "最近采集";
                case "last_none": return "暂无记录";
                case "session_stats": return "本次采集次数";
                case "radiant_guard": return "辐射果实 (ID 1000)：始终为 1 个（受保护）";
                case "protected_tag": return "受保护（原版）";
                case "presets": return "快捷预设（全部类别）";
                case "preset_vanilla": return "1 (原版)";
                case "preset_modest": return "2–4";
                case "preset_default": return "3–7";
                case "preset_rich": return "5–10";
                case "preset_generous": return "8–15";
                case "cat_berries": return "浆果灌木（红莓、蓝莓）";
                case "cat_herbs": return "野生草药（夏枯草、苎麻）";
                case "cat_bushes": return "普通灌木（木材、小木棍、纤维）";
                case "opt_bush_chop": return "砍伐灌木时同样生效";
                case "min_label": return "最小";
                case "max_label": return "最大";
                case "per_resource_hint": return "普通灌木将分别为木材、木棍与纤维单独随机";
                case "reset": return "恢复默认 (3–7)";
                case "close": return "关闭";
                case "hotkey_hint": return "菜单快捷键";
                case "unit_pcs": return "个";
                case "obj_bush": return "灌木";
                case "obj_ramie": return "苎麻";
                case "obj_cranberry": return "酸果蔓";
                case "obj_blueberry": return "蓝莓";
                case "obj_prunella": return "夏枯草";
                case "obj_radiant": return "辐射果实";
                case "item_wood": return "木材";
                case "item_twig": return "木棍";
                case "item_fibre": return "纤维";
                case "item_cranberry": return "红莓";
                case "item_blueberry": return "蓝莓";
                case "item_prunella": return "夏枯草";
                case "item_radiant": return "辐射果实";
                default: return key;
            }
        }
    }
}
