using Avalonia;
using Avalonia.Threading;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public sealed class VisibleNotesCollection : IDisposable
    {
        private sealed class Node
        {
            public required NoteViewModel Note { get; init; }
            public Node? Left { get; init; }
            public Node? Right { get; init; }
            public double MaxEnd { get; init; }
        }

        private readonly ReadOnlyObservableCollection<NoteViewModel> _source;
        private readonly ObservableCollection<NoteViewModel> _items = new();
        private readonly HashSet<NoteViewModel> _subscribed = new();
        private readonly HashSet<NoteViewModel> _selected = new();
        private readonly Dictionary<int, Node?> _rows = new();
        private Rect _viewport;
        private bool _indexDirty = true;
        private bool _refreshPending;
        private bool _disposed;

        public VisibleNotesCollection(ReadOnlyObservableCollection<NoteViewModel> source)
        {
            _source = source;
            Items = new ReadOnlyObservableCollection<NoteViewModel>(_items);
            ((INotifyCollectionChanged)_source).CollectionChanged += OnCollectionChanged;
            SynchronizeSubscriptions();
        }

        public ReadOnlyObservableCollection<NoteViewModel> Items { get; }

        public void UpdateViewport(Rect viewport)
        {
            _viewport = viewport;
            QueueRefresh();
        }

        private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            SynchronizeSubscriptions();
            _indexDirty = true;
            QueueRefresh();
        }

        private void SynchronizeSubscriptions()
        {
            var current = _source.ToHashSet();
            foreach (var note in _subscribed.Where(n => !current.Contains(n)).ToArray())
            {
                note.PropertyChanged -= OnNoteChanged;
                _subscribed.Remove(note);
                _selected.Remove(note);
            }

            foreach (var note in current)
            {
                if (_subscribed.Add(note))
                    note.PropertyChanged += OnNoteChanged;
                if (note.IsSelected)
                    _selected.Add(note);
            }
        }

        private void OnNoteChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (sender is not NoteViewModel note)
                return;

            if (e.PropertyName == nameof(NoteViewModel.IsSelected))
            {
                if (note.IsSelected)
                    _selected.Add(note);
                else
                    _selected.Remove(note);
            }
            else if (e.PropertyName is nameof(NoteViewModel.X) or nameof(NoteViewModel.Width)
                or nameof(NoteViewModel.Row) or nameof(NoteViewModel.Y) or null or "")
            {
                _indexDirty = true;
            }
            else
            {
                return;
            }

            QueueRefresh();
        }

        private void QueueRefresh()
        {
            if (_disposed || _refreshPending)
                return;
            _refreshPending = true;
            Dispatcher.UIThread.Post(Refresh, DispatcherPriority.Render);
        }

        private void Refresh()
        {
            _refreshPending = false;
            if (_disposed)
                return;

            if (_indexDirty)
            {
                _rows.Clear();
                foreach (var row in _source.GroupBy(n => n.Row))
                {
                    var notes = row.OrderBy(n => n.X).ToArray();
                    _rows[row.Key] = Build(notes, 0, notes.Length);
                }
                _indexDirty = false;
            }

            var visible = new HashSet<NoteViewModel>(_selected);
            foreach (var row in _rows)
            {
                var y = row.Key * PianoRollCoordinates.RowHeight;
                if (y <= _viewport.Bottom && y + PianoRollCoordinates.RowHeight >= _viewport.Top)
                    Query(row.Value, _viewport.Left, _viewport.Right, visible);
            }

            // Keep selected controls alive during captured drags and keyboard interaction.
            for (var i = _items.Count - 1; i >= 0; i--)
            {
                if (!visible.Contains(_items[i]))
                    _items.RemoveAt(i);
            }
            var realized = _items.ToHashSet();
            foreach (var note in visible)
            {
                if (realized.Add(note))
                    _items.Add(note);
            }
        }

        private static Node? Build(NoteViewModel[] notes, int start, int count)
        {
            if (count == 0)
                return null;
            var middle = start + count / 2;
            var left = Build(notes, start, middle - start);
            var right = Build(notes, middle + 1, start + count - middle - 1);
            return new Node
            {
                Note = notes[middle],
                Left = left,
                Right = right,
                MaxEnd = Math.Max(notes[middle].X + notes[middle].Width,
                    Math.Max(left?.MaxEnd ?? 0, right?.MaxEnd ?? 0))
            };
        }

        private static void Query(Node? node, double start, double end, HashSet<NoteViewModel> result)
        {
            if (node == null || node.MaxEnd < start)
                return;
            Query(node.Left, start, end, result);
            if (node.Note.X > end)
                return;
            if (node.Note.X + node.Note.Width >= start)
                result.Add(node.Note);
            Query(node.Right, start, end, result);
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            ((INotifyCollectionChanged)_source).CollectionChanged -= OnCollectionChanged;
            foreach (var note in _subscribed)
                note.PropertyChanged -= OnNoteChanged;
            _subscribed.Clear();
            _selected.Clear();
            _rows.Clear();
            _items.Clear();
        }
    }
}
