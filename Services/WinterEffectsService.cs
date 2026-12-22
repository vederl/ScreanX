using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ScreanX.Services
{
    public sealed class WinterEffectsService
    {
        private sealed class Snowflake
        {
            public Ellipse Shape { get; init; } = null!;
            public double X { get; set; }
            public double Y { get; set; }
            public double SpeedY { get; set; }
            public double SwayAmp { get; set; }
            public double SwayFreq { get; set; }
            public double Phase { get; set; }
            public double BaseOpacity { get; set; }
        }

        private readonly Canvas _canvas;
        private readonly Random _rng = new();
        private readonly List<Snowflake> _flakes = new();
        private DateTime _lastTick = DateTime.UtcNow;
        private double _elapsed;
        private bool _running;

        public WinterEffectsService(Canvas canvas)
        {
            _canvas = canvas;
        }

        public void SetEnabled(bool enabled)
        {
            if (enabled == _running) return;
            _running = enabled;

            if (enabled)
            {
                _canvas.Visibility = Visibility.Visible;
                EnsureFlakes(42);
                _lastTick = DateTime.UtcNow;
                CompositionTarget.Rendering += OnRendering;
            }
            else
            {
                CompositionTarget.Rendering -= OnRendering;
                _canvas.Visibility = Visibility.Collapsed;
            }
        }

        private void EnsureFlakes(int count)
        {
            if (_flakes.Count >= count) return;
            double w = Math.Max(_canvas.ActualWidth, 1020);
            double h = Math.Max(_canvas.ActualHeight, 710);

            while (_flakes.Count < count)
            {
                double size = 2.2 + _rng.NextDouble() * 4.2;
                double opacity = 0.22 + _rng.NextDouble() * 0.48;
                var ellipse = new Ellipse
                {
                    Width = size,
                    Height = size,
                    Fill = new SolidColorBrush(Color.FromArgb(255, 224, 246, 255)),
                    Opacity = opacity,
                    IsHitTestVisible = false
                };

                double x = _rng.NextDouble() * w;
                double y = _rng.NextDouble() * h;
                Canvas.SetLeft(ellipse, x);
                Canvas.SetTop(ellipse, y);
                _canvas.Children.Add(ellipse);

                _flakes.Add(new Snowflake
                {
                    Shape = ellipse,
                    X = x,
                    Y = y,
                    SpeedY = 18.0 + _rng.NextDouble() * 34.0,
                    SwayAmp = 8.0 + _rng.NextDouble() * 18.0,
                    SwayFreq = 0.6 + _rng.NextDouble() * 1.1,
                    Phase = _rng.NextDouble() * Math.PI * 2.0,
                    BaseOpacity = opacity
                });
            }
        }

        private void OnRendering(object? sender, EventArgs e)
        {
            if (!_running) return;

            var now = DateTime.UtcNow;
            double dt = Math.Min((now - _lastTick).TotalSeconds, 0.05);
            _lastTick = now;
            _elapsed += dt;

            double w = _canvas.ActualWidth;
            double h = _canvas.ActualHeight;
            if (w <= 0 || h <= 0) return;

            for (int i = 0; i < _flakes.Count; i++)
            {
                var f = _flakes[i];
                f.Y += f.SpeedY * dt;
                if (f.Y > h + 8)
                {
                    f.Y = -8;
                    f.X = _rng.NextDouble() * w;
                }

                double dx = Math.Sin(_elapsed * f.SwayFreq + f.Phase) * f.SwayAmp;
                Canvas.SetLeft(f.Shape, f.X + dx);
                Canvas.SetTop(f.Shape, f.Y);
                f.Shape.Opacity = f.BaseOpacity * (0.75 + 0.25 * Math.Sin(_elapsed * 1.8 + f.Phase));
            }
        }
    }
}
