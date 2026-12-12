using System;
using System.Collections.Generic;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public record PianoRollHelpSection(string Title, string Text);

    public static class PianoRollHelpContent
    {
        public static IReadOnlyList<PianoRollHelpSection> GetSections() =>
            GetSections(OperatingSystem.IsMacOS());

        public static string GetUndoShortcut(bool isMacOS) => isMacOS ? "⌘ Command+Z" : "Ctrl+Z";

        public static string GetRedoShortcut(bool isMacOS) => isMacOS ? "⌘ Command+⇧ Shift+Z" : "Ctrl+Y";

        public static IReadOnlyList<PianoRollHelpSection> GetSections(bool isMacOS)
        {
            var ctrl = isMacOS ? "⌃ Control" : "Ctrl";
            var shift = isMacOS ? "⇧ Shift" : "Shift";
            var alt = isMacOS ? "⌥ Option" : "Alt";
            var delete = isMacOS ? "fn+Delete (⌦)" : "Delete";
            var esc = isMacOS ? "esc" : "Esc";

            return new[]
            {
                new PianoRollHelpSection("Notes drawing",
                    $"Drag across empty space to draw a note in that row. Press {esc} while dragging to cancel."),
                new PianoRollHelpSection("Notes selection",
                    $"Click a note to select it. {ctrl}+click a note to add it to or remove it from the selection. " +
                    $"{ctrl}+drag across empty space to add the notes inside or touching the rectangle to the selection. " +
                    "Click empty space to clear the selection. Selected notes are orange."),
                new PianoRollHelpSection("Notes editing",
                    "Drag a selected note to move all selected notes together. Drag a note's left or right edge to resize it; " +
                    "if the note is selected, all selected notes are resized together. " +
                    $"Press {delete} to remove the selected notes. Press {esc} to cancel a move or resize."),
                new PianoRollHelpSection("Notes velocity",
                    "The color of an unselected note shows its velocity: the higher the velocity, the more saturated the color. " +
                    $"Hold {alt} and drag a note up or down to change its velocity; a slider shows the new value. Press {esc} to cancel the change."),
                new PianoRollHelpSection("Undo and redo",
                    $"Press {GetUndoShortcut(isMacOS)} or click Undo to revert the last notes edit, and press {GetRedoShortcut(isMacOS)} or click Redo to reapply it. " +
                    "Drawing, deleting, moving, resizing and changing velocity of notes, generating and processing notes, " +
                    $"and all notes recorded during a single recording are undone as one step each. Up to {NotesEditHistory.MaxEditsCount} edits are kept."),
                new PianoRollHelpSection("Snapping",
                    "When Snap to grid (the magnet button in the toolbar) is enabled, notes, recorded notes and playback region boundaries snap to the selected grid step. " +
                    $"Hold {shift} while moving or resizing notes to bypass snapping."),
                new PianoRollHelpSection("Playhead",
                    "Click empty space in the piano roll to move the playhead there."),
                new PianoRollHelpSection("Playback region",
                    "Drag on the ruler to set a playback region, or drag its edges to resize it. Click away from the edges to clear it."),
                new PianoRollHelpSection("Zooming",
                    $"Use the zoom sliders, or hold {ctrl} and scroll over the piano roll to zoom horizontally or over the keyboard to zoom vertically."),
                new PianoRollHelpSection("Piano keys",
                    "Press a key on the piano keyboard to play its note on the selected output endpoint. The note stops when you release the mouse button."),
                new PianoRollHelpSection("MIDI status",
                    "The left part of the bottom panel shows whether all MIDI functions are available on your system. " +
                    "If some of them are not, hover over the warning icon to see what is unavailable."),
            };
        }
    }
}
