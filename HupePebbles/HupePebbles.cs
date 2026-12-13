// HupePebbles – Test-Mod: gibt bei jedem Hupen Pebbles gut (Standard: 1 pro Hupen,
// Einstellung in der MelonLoader-Konfiguration "HupePebbles" → PebblesProHupe).
//
// Funktionsweise: reines OnUpdate-Polling der Eingabe GameInput.instance.playerInputActions
// .Driving.HonkHorn ( Rising-Edge: nur beim Anfang eines Hupens, nicht beim Halten ).
// Gutschrift über PlayerInventory.AddItem per Reflection – wie bei den Aufträgen v1.0.1,
// weil das Spiel-Update vom 24.11.2026 AddItem um "ProfileSave profile" erweitert hat.
//
// Kein Harmony, keine Patches, kein Spielcode verändert. Die Mod liest nur die Hupen-Eingabe
// und schreibt über die spieleigene AddItem-Methode Pebbles ins Inventar.
// Ergebnis steht in MelonLoader/Latest.log unter [HupePebbles].

using System;
using System.Linq;
using Il2Cpp;
using MelonLoader;

[assembly: MelonInfo(typeof(HupePebbles.Mod), "HupePebbles", "1.0.0", "Valentin Gehmacher")]
[assembly: MelonGame("Funselektor", "over the hill")]

namespace HupePebbles
{
    public class Mod : MelonMod
    {
        MelonPreferences_Entry<int> _menge;
        bool _vorherGedrueckt;
        System.Reflection.MethodInfo _addItem;

        public override void OnInitializeMelon()
        {
            var kat = MelonPreferences.CreateCategory("HupePebbles");
            _menge = kat.CreateEntry("PebblesProHupe", 1, description: "Pebbles, die pro Hupen gutgeschrieben werden");
            LoggerInstance.Msg("Geladen – jede Hupe schreibt Pebbles gut (Amount siehe Konfiguration HupePebbles.PebblesProHupe).");
        }

        public override void OnUpdate()
        {
            bool gedrueckt = HonkGedrueckt();
            if (gedrueckt && !_vorherGedrueckt) Gutschreiben();
            _vorherGedrueckt = gedrueckt;
        }

        /// Aktueller Zustand der Hupe-Eingabe. null-safe für Menü/lobby (GameInput noch nicht da).
        static bool HonkGedrueckt()
        {
            try
            {
                var gi = GameInput.instance;
                var pia = gi?.playerInputActions;
                if (pia == null) return false;
                var horn = pia.Driving?.HonkHorn;
                return horn != null && horn.IsPressed();
            }
            catch { return false; }
        }

        void Gutschreiben()
        {
            try
            {
                var m = PlayerInventoryManager.Instance;
                var inv = m?.Inventory;
                if (inv == null) { LoggerInstance.Warning("Kein Inventar (im Menü?) – keine Gutschrift."); return; }

                int menge = _menge.Value;
                if (menge <= 0) return;

                var add = AddItemMethode();
                if (add == null) { LoggerInstance.Error("Keine passende AddItem-Methode im Spiel – Spiel-Update?"); return; }

                var ps = add.GetParameters();
                var args = new object[ps.Length];
                args[0] = m.MoneyItemId;
                args[1] = menge;
                for (int i = 2; i < ps.Length; i++)
                    args[i] = ps[i].HasDefaultValue ? ps[i].DefaultValue
                            : ps[i].ParameterType.IsValueType ? Activator.CreateInstance(ps[i].ParameterType) : null;

                int vorher = inv.GetItemsCount(m.MoneyItemId);
                add.Invoke(inv, args);
                int nachher = inv.GetItemsCount(m.MoneyItemId);
                LoggerInstance.Msg($"+{menge} Pebbles beim Hupen: Kontostand {vorher} -> {nachher}");
                if (nachher != vorher + menge)
                    LoggerInstance.Warning("Kontostand hat sich nicht wie erwartet geändert – Spiel-Update?");
            }
            catch (Exception e)
            {
                LoggerInstance.Error("Gutschrift fehlgeschlagen: " + (e.InnerException?.Message ?? e.Message));
            }
        }

        /// AddItem(UInt32 itemId, Int32 count, …) zur Laufzeit finden – unempfindlich gegen
        /// Parameter-Änderungen durch Spiel-Updates (das Profil bekommt seinen Standardwert null).
        System.Reflection.MethodInfo AddItemMethode()
        {
            if (_addItem != null) return _addItem;
            _addItem = typeof(PlayerInventory)
                .GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
                .Where(x => x.Name == "AddItem")
                .Select(x => (m: x, p: x.GetParameters()))
                .Where(x => x.p.Length >= 2 && x.p[0].ParameterType == typeof(uint) && x.p[1].ParameterType == typeof(int)
                            && x.p.Skip(2).All(p => p.HasDefaultValue || !p.ParameterType.IsValueType || p.ParameterType == typeof(bool)))
                .OrderBy(x => x.p.Length)
                .Select(x => x.m)
                .FirstOrDefault();
            if (_addItem != null)
                LoggerInstance.Msg("Gutschrift über AddItem(" + string.Join(", ", _addItem.GetParameters().Select(p => p.ParameterType.Name)) + ")");
            return _addItem;
        }
    }
}
