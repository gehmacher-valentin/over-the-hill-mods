# HupePebbles

Kleine Mod, die dir **bei jedem Hupen Pebbles** auf dein Konto schreibt (Standard: 1 pro Hupe).

- Gezählt wird der Hupe-**Anfang**: Wenn du die Hupe hältst oder mehrmals hintereinander drückst, wird nur einmal pro Hupe gutgeschrieben.
- Nur dein **eigenes** Guthaben wird gutgeschrieben (gemessen wird deine lokale Eingabe). Im Multiplayer hören dich die anderen Spieler trotzdem hupen.
- Keine Tastenbelegung; die Menge lässt sich in den Einstellungen ändern.

## Installation

Du brauchst MelonLoader 0.7.3, die Anleitung steht im [Haupt-README](../README.md). Danach legst du `HupePebbles.dll` in den [`Mods`-Ordner](../README.md#wo-liegt-der-mods-ordner) im Spielverzeichnis.

Die Menge steht in der MelonLoader-Konfiguration `MelonPrefs.cfg`: Kategorie `HupePebbles`, Eintrag `PebblesProHupe`. Die Datei entsteht beim ersten Spielstart mit der Mod.

## Technik

- Jede Frame wird die Eingabe `GameInput.instance.playerInputActions.Driving.HonkHorn` abgefragt (OnUpdate-Polling); bei der steigenden Flanke (Taste neu gedrückt) wird gutgeschrieben. Kein Harmony, keine Patches.
- Die Gutschrift läuft über `PlayerInventory.AddItem` **per Reflection** (`AddItem(UInt32 itemId, Int32 count, …)`). Das Spiel-Update vom 24.11.2026 hat die Methode um den Parameter `ProfileSave profile` erweitert; ein fest compilierter Aufruf wäre dann mit „Method not found“ abgestürzt. Die Reflection findet die aktuelle Signatur zur Laufzeit; `profile` bekommt seinen Standardwert `null` (im Spiel getestet, 13.12.2026).
- Jede Gutschrift wird mit Kontostand davor und danach in `MelonLoader/Latest.log` protokolliert.
