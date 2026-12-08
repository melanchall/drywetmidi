using System;
using System.Collections.Generic;
using Melanchall.DryWetMidi.Interaction;

namespace Melanchall.DryWetMidi.PianoRoll
{
    internal static class TimelineTicks
    {
        private const long MaximumIndex = 1L << 52;

        internal readonly record struct Tick(long Index, double X, ITimeSpan Time);

        internal static bool TryGetViewport(double start, double end, double width, double zoom,
            out double left, out double right)
        {
            left = double.IsFinite(start) ? Math.Max(0, start) : 0;
            right = double.IsNaN(end) ? width : end;
            return double.IsFinite(zoom) && zoom > 0 && double.IsFinite(3 / zoom) &&
                double.IsFinite(right) && right >= left && double.IsFinite(right * zoom);
        }

        internal static IEnumerable<Tick> Enumerate(MainWindowViewModel vm, ITimeSpan step,
            double left, double right, double zoom, double minimumPixelDistance = 5)
        {
            double Position(long index)
            {
                try
                {
                    var x = vm.TimeToX(step.Multiply(index));
                    return double.IsFinite(x) ? x : double.PositiveInfinity;
                }
                catch (ArgumentException) { return double.PositiveInfinity; }
                catch (OverflowException) { return double.PositiveInfinity; }
            }

            // Conversion is intentionally performed at each searched index: tempo and
            // signature changes make an origin-derived pixels-per-step incorrect.
            long Seek(long first, double target)
            {
                if (Position(first) >= target)
                    return first;
                long low = first;
                long distance = 1;
                long high = Math.Min(MaximumIndex, first + distance);
                while (high < MaximumIndex && Position(high) < target)
                {
                    low = high;
                    distance = Math.Min(MaximumIndex, distance * 2);
                    high = Math.Min(MaximumIndex, first + distance);
                }
                while (high - low > 1)
                {
                    var middle = low + (high - low) / 2;
                    if (Position(middle) < target)
                        low = middle;
                    else
                        high = middle;
                }
                return high;
            }

            var origin = Position(0);
            var next = Position(1);
            if (!double.IsFinite(origin) || !double.IsFinite(next) || next <= origin)
                yield break;

            var first = Seek(0, left);
            var last = Seek(first, right);
            var minimumDistance = minimumPixelDistance / zoom;
            if (!double.IsFinite(minimumDistance) || minimumDistance <= 0)
                yield break;

            // Subdivide index-anchored dyadic blocks, not distances measured from the
            // viewport's first tick. The selected indices therefore cannot crawl when
            // scrolling. Actual converted block endpoints retain tempo/signature changes.
            // Only cover the viewport: converting MaximumIndex can overflow time spans.
            long upper = 1;
            while (upper <= last && upper < MaximumIndex)
                upper *= 2;
            var pending = new Stack<(long Low, long High, double Left, double Right)>(54);
            pending.Push((0, upper, origin, Position(upper)));
            while (pending.Count > 0)
            {
                var block = pending.Pop();
                if (block.High <= first || block.Low > last || block.Left > right)
                    continue;
                if (block.High - block.Low > 1 &&
                    (!double.IsFinite(block.Right) || block.Right - block.Left >= 2 * minimumDistance))
                {
                    var middle = block.Low + (block.High - block.Low) / 2;
                    var middleX = Position(middle);
                    pending.Push((middle, block.High, middleX, block.Right));
                    pending.Push((block.Low, middle, block.Left, middleX));
                    continue;
                }
                if (block.Low >= first && double.IsFinite(block.Left))
                    yield return new Tick(block.Low, block.Left, step.Multiply(block.Low));
            }
        }
    }
}
