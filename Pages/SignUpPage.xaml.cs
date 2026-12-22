using ApiInterface.ApiInterface;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Model;
using ApiInterface;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace UltimateSurveillanceClient
{
    /// <summary>
    /// Interaction logic for SignUpPage.xaml
    /// </summary>
    public partial class SignUpPage : Page
    {

        #region Low-Poly Mesh
        private sealed class MeshVertex
        {
            public double BaseX;
            public double BaseY;
            public double X;
            public double Y;
            public double Phase;
            public double AmpX;
            public double AmpY;
            public double Speed;
        }

        private sealed class MeshTriangle
        {
            public required MeshVertex A;
            public required MeshVertex B;
            public required MeshVertex C;
            public required Polygon Poly;
            public required SolidColorBrush Brush;
            public double BaseHue;
            public double HueSpeed;
        }

        private const double TargetCellSize = 92.0;
        private const int MinCols = 3;
        private const int MaxCols = 10;
        private const int MinRows = 4;
        private const int MaxRows = 12;

        // Ember-orange hue band (deep burnt orange ~12° to warm tangerine ~30°)
        private const double MinEmberHue = 12.0;
        private const double EmberHueSpan = 18.0;

        private readonly Random _rng = new();
        private readonly List<MeshVertex> _vertices = new();
        private readonly List<MeshTriangle> _triangles = new();
        private int _cols;
        private int _rows;
        private double _lastWidth;
        private double _lastHeight;
        private double _time;
        private bool _isRenderingHooked;

        private void OnParticleCanvasSizeChanged(object sender, SizeChangedEventArgs e)
        {
            double w = ParticleCanvas.ActualWidth;
            double h = ParticleCanvas.ActualHeight;
            if (w <= 0 || h <= 0)
                return;

            int cols = Math.Clamp((int)Math.Round(w / TargetCellSize), MinCols, MaxCols);
            int rows = Math.Clamp((int)Math.Round(h / TargetCellSize), MinRows, MaxRows);

            if (_vertices.Count == 0 || cols != _cols || rows != _rows)
            {
                RebuildMesh(cols, rows, w, h);
            }
            else
            {
                RescaleVertices(w, h);
            }

            _lastWidth = w;
            _lastHeight = h;
            HookRendering();
        }

        private void RebuildMesh(int cols, int rows, double w, double h)
        {
            _cols = cols;
            _rows = rows;

            ParticleCanvas.Children.Clear();
            _vertices.Clear();
            _triangles.Clear();

            double cellW = w / cols;
            double cellH = h / rows;

            // 1. Create grid vertices (edges pinned so the mesh fills the entire region)
            var grid = new MeshVertex[cols + 1, rows + 1];
            for (int r = 0; r <= rows; r++)
            {
                for (int c = 0; c <= cols; c++)
                {
                    double bx = c * cellW;
                    double by = r * cellH;
                    bool isEdge = c == 0 || c == cols || r == 0 || r == rows;

                    double jitterX = isEdge ? 0 : (_rng.NextDouble() - 0.5) * cellW * 0.55;
                    double jitterY = isEdge ? 0 : (_rng.NextDouble() - 0.5) * cellH * 0.55;

                    var v = new MeshVertex
                    {
                        BaseX = bx,
                        BaseY = by,
                        X = bx + jitterX,
                        Y = by + jitterY,
                        Phase = _rng.NextDouble() * Math.PI * 2,
                        AmpX = isEdge ? 0 : cellW * (0.12 + _rng.NextDouble() * 0.14),
                        AmpY = isEdge ? 0 : cellH * (0.12 + _rng.NextDouble() * 0.14),
                        Speed = 0.012 + _rng.NextDouble() * 0.018
                    };

                    grid[c, r] = v;
                    _vertices.Add(v);
                }
            }

            // 2. Tessellate each cell into 2 filled triangles with warm ember-orange facet borders
            var edgeStroke = new SolidColorBrush(Color.FromArgb(48, 253, 186, 116));
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    var v00 = grid[c, r];
                    var v10 = grid[c + 1, r];
                    var v01 = grid[c, r + 1];
                    var v11 = grid[c + 1, r + 1];

                    if ((r + c) % 2 == 0)
                    {
                        AddTriangle(v00, v10, v11, c, r, 0, edgeStroke);
                        AddTriangle(v00, v11, v01, c, r, 1, edgeStroke);
                    }
                    else
                    {
                        AddTriangle(v00, v10, v01, c, r, 0, edgeStroke);
                        AddTriangle(v10, v11, v01, c, r, 1, edgeStroke);
                    }
                }
            }
        }

        private void AddTriangle(MeshVertex a, MeshVertex b, MeshVertex c, int col, int row, int half, Brush stroke)
        {
            double baseHue = MinEmberHue + ((col * 5.0 + row * 7.0 + half * 6.0) % EmberHueSpan);
            var brush = new SolidColorBrush(ColorFromHsl(baseHue, 0.88, 0.24));

            var poly = new Polygon
            {
                Fill = brush,
                Stroke = stroke,
                StrokeThickness = 0.75,
                StrokeLineJoin = PenLineJoin.Round,
                Opacity = 0.74,
                IsHitTestVisible = false,
                Points = new PointCollection(3)
                {
                    new Point(a.X, a.Y),
                    new Point(b.X, b.Y),
                    new Point(c.X, c.Y)
                }
            };

            ParticleCanvas.Children.Add(poly);
            _triangles.Add(new MeshTriangle
            {
                A = a,
                B = b,
                C = c,
                Poly = poly,
                Brush = brush,
                BaseHue = baseHue,
                HueSpeed = 0.22 + _rng.NextDouble() * 0.28
            });
        }

        private void RescaleVertices(double w, double h)
        {
            if (_lastWidth <= 0 || _lastHeight <= 0) return;

            double sx = w / _lastWidth;
            double sy = h / _lastHeight;

            foreach (var v in _vertices)
            {
                v.BaseX *= sx;
                v.BaseY *= sy;
                v.X *= sx;
                v.Y *= sy;
                v.AmpX *= sx;
                v.AmpY *= sy;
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
            if (_triangles.Count == 0) return;
            _time += 1.0;

            // Gentle breathing motion on interior vertices
            for (int i = 0; i < _vertices.Count; i++)
            {
                var v = _vertices[i];
                if (v.AmpX == 0 && v.AmpY == 0) continue;

                double t = _time * v.Speed + v.Phase;
                v.X = v.BaseX + Math.Cos(t) * v.AmpX;
                v.Y = v.BaseY + Math.Sin(t * 0.85) * v.AmpY;
            }

            // Update triangle vertices and oscillate hue strictly inside ember orange (12°–30°)
            for (int i = 0; i < _triangles.Count; i++)
            {
                var tri = _triangles[i];
                tri.Poly.Points[0] = new Point(tri.A.X, tri.A.Y);
                tri.Poly.Points[1] = new Point(tri.B.X, tri.B.Y);
                tri.Poly.Points[2] = new Point(tri.C.X, tri.C.Y);

                double hueWave = 0.5 + 0.5 * Math.Sin(_time * tri.HueSpeed * 0.06 + tri.BaseHue * 0.4);
                double hue = MinEmberHue + hueWave * EmberHueSpan;
                double lightness = 0.16 + 0.11 * (0.5 + 0.5 * Math.Sin(_time * 0.02 + tri.BaseHue));
                tri.Brush.Color = ColorFromHsl(hue, 0.88, lightness);
            }
        }

        private static Color ColorFromHsl(double hue, double sat, double light)
        {
            double c = (1.0 - Math.Abs(2.0 * light - 1.0)) * sat;
            double x = c * (1.0 - Math.Abs((hue / 60.0) % 2.0 - 1.0));
            double m = light - c / 2.0;

            double r1, g1, b1;
            if (hue < 60) { r1 = c; g1 = x; b1 = 0; }
            else if (hue < 120) { r1 = x; g1 = c; b1 = 0; }
            else if (hue < 180) { r1 = 0; g1 = c; b1 = x; }
            else if (hue < 240) { r1 = 0; g1 = x; b1 = c; }
            else if (hue < 300) { r1 = x; g1 = 0; b1 = c; }
            else { r1 = c; g1 = 0; b1 = x; }

            return Color.FromRgb(
                (byte)Math.Clamp((r1 + m) * 255.0, 0, 255),
                (byte)Math.Clamp((g1 + m) * 255.0, 0, 255),
                (byte)Math.Clamp((b1 + m) * 255.0, 0, 255));
        }
        #endregion
        private readonly ApiService _apiService = new ApiService();

        public SignUpPage()
        {
            InitializeComponent();
            LoadCities();

            Loaded += OnPageLoaded;
            Unloaded += OnPageUnloaded;
            ParticleCanvas.SizeChanged += OnParticleCanvasSizeChanged;
        }

        private void OnPageLoaded(object sender, RoutedEventArgs e)
        {
            HookRendering();
        }

        private void OnPageUnloaded(object sender, RoutedEventArgs e)
        {
            UnhookRendering();
        }



        private async Task LoadCities()
        {
            try
            {
                List<City>? cities = await _apiService.GetAllCities();
                CityComboBox.ItemsSource = cities;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load cities: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SignUpButton_Click(object sender, RoutedEventArgs e)
        {
            string identityNumber = IdentityNumberTextBox.Text.Trim();
            string firstName = FirstNameTextBox.Text.Trim();
            string lastName = LastNameTextBox.Text.Trim();
            string phoneNumber = PhoneNumberTextBox.Text.Trim();
            string email = EmailTextBox.Text.Trim();
            DateTime? birthDate = BirthDatePicker.SelectedDate;
            string? city = CityComboBox.SelectedItem as string;
            string? district = DistrictComboBox.SelectedItem as string;

            if (string.IsNullOrWhiteSpace(identityNumber) ||
                string.IsNullOrWhiteSpace(firstName) ||
                string.IsNullOrWhiteSpace(lastName) ||
                string.IsNullOrWhiteSpace(city) ||
                string.IsNullOrWhiteSpace(district))
            {
                MessageBox.Show("Please complete all required fields, including city and district.",
                    "Missing Information", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // TODO: Save user or navigate to the next page
            MessageBox.Show($"Account details captured for {firstName} {lastName} ({city} - {district}).");
        }

        private void CityComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }

        private void LogInRedirectButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new LogInPage());
        }
    }
}
