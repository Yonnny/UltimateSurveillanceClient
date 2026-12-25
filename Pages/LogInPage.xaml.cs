using ApiInterface;
using ApiInterface.ApiInterface;
using Model;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using UltimateSurveillanceClient.Pages;

namespace UltimateSurveillanceClient
{
    /// <summary>
    /// Interaction logic for LogInPage.xaml
    /// </summary>
    public partial class LogInPage : Page
    {
        private readonly ApiService _apiService = new ApiService();

        #region Particle Cooking
        private sealed class Particle
        {
            public double X;
            public double Y;
            public double Vx;
            public double Vy;
            public required Ellipse Dot;
        }

        private const int ParticleCount = 55;
        private const double MaxConnectionDistance = 125.0;

        private readonly Random _rng = new();
        private readonly List<Particle> _particles = new();
        private readonly List<Line> _lines = new();
        private bool _isRenderingHooked;

        private void OnParticleCanvasSizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (ParticleCanvas.ActualWidth <= 0 || ParticleCanvas.ActualHeight <= 0)
                return;

            if (_particles.Count == 0)
            {
                EnsureParticlesInitialized();
                HookRendering();
            }

            foreach (var p in _particles)
            {
                p.X = Math.Clamp(p.X, 0, ParticleCanvas.ActualWidth);
                p.Y = Math.Clamp(p.Y, 0, ParticleCanvas.ActualHeight);
            }
        }

        private void EnsureParticlesInitialized()
        {
            if (_particles.Count > 0 || ParticleCanvas.ActualWidth <= 0 || ParticleCanvas.ActualHeight <= 0)
                return;

            double w = ParticleCanvas.ActualWidth;
            double h = ParticleCanvas.ActualHeight;

            int pairCount = ParticleCount * (ParticleCount - 1) / 2;
            for (int i = 0; i < pairCount; i++)
            {
                var line = new Line
                {
                    Stroke = new SolidColorBrush(Color.FromRgb(56, 189, 248)),
                    StrokeThickness = 1.0,
                    Opacity = 0,
                    IsHitTestVisible = false
                };
                _lines.Add(line);
                ParticleCanvas.Children.Add(line);
            }

            for (int i = 0; i < ParticleCount; i++)
            {
                double radius = _rng.NextDouble() * 1.8 + 1.8;
                double speed = _rng.NextDouble() * 0.7 + 0.25;
                double angle = _rng.NextDouble() * Math.PI * 2;

                var dot = new Ellipse
                {
                    Width = radius * 2,
                    Height = radius * 2,
                    Fill = new SolidColorBrush(Color.FromArgb(220, 125, 211, 252)),
                    IsHitTestVisible = false
                };

                var p = new Particle
                {
                    X = _rng.NextDouble() * w,
                    Y = _rng.NextDouble() * h,
                    Vx = Math.Cos(angle) * speed,
                    Vy = Math.Sin(angle) * speed,
                    Dot = dot
                };

                _particles.Add(p);
                ParticleCanvas.Children.Add(dot);
            }
        }

        private void HookRendering()
        {
            if (_isRenderingHooked) return;
            CompositionTarget.Rendering += OnRendering;
            _isRenderingHooked = true;
        }

        private void UnhookRendering()
        {
            if (!_isRenderingHooked) return;
            CompositionTarget.Rendering -= OnRendering;
            _isRenderingHooked = false;
        }

        private void OnRendering(object? sender, EventArgs e)
        {
            double w = ParticleCanvas.ActualWidth;
            double h = ParticleCanvas.ActualHeight;
            if (w <= 0 || h <= 0 || _particles.Count == 0) return;

            for (int i = 0; i < _particles.Count; i++)
            {
                var p = _particles[i];

                // velocities
                p.X += p.Vx;
                p.Y += p.Vy;


                // bounce back the walls
                if (p.X <= 0) { p.X = 0; p.Vx = Math.Abs(p.Vx); }
                else if (p.X >= w) { p.X = w; p.Vx = -Math.Abs(p.Vx); }

                if (p.Y <= 0) { p.Y = 0; p.Vy = Math.Abs(p.Vy); }
                else if (p.Y >= h) { p.Y = h; p.Vy = -Math.Abs(p.Vy); }

                // Set dot location
                Canvas.SetLeft(p.Dot, p.X - p.Dot.Width / 2);
                Canvas.SetTop(p.Dot, p.Y - p.Dot.Height / 2);
            }

            int lineIndex = 0;
            double maxDistSq = MaxConnectionDistance * MaxConnectionDistance;

            for (int i = 0; i < _particles.Count; i++)
            {
                var a = _particles[i];
                for (int j = i + 1; j < _particles.Count; j++)
                {
                    var b = _particles[j];
                    var line = _lines[lineIndex++];

                    double dx = b.X - a.X;
                    double dy = b.Y - a.Y;
                    double distSq = dx * dx + dy * dy;

                    if (distSq < maxDistSq)
                    {
                        double dist = Math.Sqrt(distSq);
                        double t = 1.0 - (dist / MaxConnectionDistance);
                        line.X1 = a.X;
                        line.Y1 = a.Y;
                        line.X2 = b.X;
                        line.Y2 = b.Y;
                        line.Opacity = t * 0.45;
                    }
                    else if (line.Opacity > 0)
                    {
                        line.Opacity = 0;
                    }
                }
            }
        }
        #endregion
        public LogInPage()
        {
            InitializeComponent();

            Loaded += OnPageLoaded;
            Unloaded += OnPageUnloaded;
            ParticleCanvas.SizeChanged += OnParticleCanvasSizeChanged;
        }

        private void OnPageLoaded(object sender, RoutedEventArgs e)
        {
            EnsureParticlesInitialized();
            HookRendering();
        }

        private void OnPageUnloaded(object sender, RoutedEventArgs e)
        {
            UnhookRendering();
        }

        private async void LogInButton_Click(object sender, RoutedEventArgs e) // might need to remove async
        {
            string identityNumber = IdentityNumberTextBox.Text.Trim();
            string password = PasswordBox.Password.Trim();

            IdentityNumberTextBox.Clear();
            PasswordBox.Clear();

            Citizen a = await _apiService.LoginAttempt(identityNumber, password);
            if (a.IdentityNumber == identityNumber)
            {
                NavigationService.Navigate(new DashboardPage());
            }
            else
            {
                MessageBox.Show(
                        "Invalid arguments!",
                        "Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error
                                );
            }


        }

        private void SignUpRedirectButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new SignUpPage());
        }
    }
}
