using CommunityToolkit.Mvvm.ComponentModel;
using System;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public partial class MainWindowViewModel
    {
        public double MinZoomY { get; } = -5;

        public double MaxZoomY { get; } = 5;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ZoomLevelY))]
        public partial double ZoomY { get; set; }

        public double ZoomLevelY =>
            GetZoomRatio(ZoomY, MinZoomY, MaxZoomY);

        public double MinZoomX { get; } = -10;

        public double MaxZoomX { get; } = 10;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ZoomLevelX), nameof(InverseZoomLevelX))]
        public partial double ZoomX { get; set; }

        public double ZoomLevelX =>
            GetZoomRatio(ZoomX, MinZoomX, MaxZoomX);

        public double InverseZoomLevelX => 1.0 / ZoomLevelX;

        private double GetZoomRatio(double zoomValue, double minZoomValue, double maxZoomValue) => zoomValue >= 0
            ? Math.Pow(maxZoomValue, zoomValue / maxZoomValue)
            : Math.Pow(Math.Abs(minZoomValue), zoomValue / Math.Abs(minZoomValue));
    }
}
