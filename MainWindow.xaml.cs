using ScottPlot;
using ScottPlot.Plottables;
using ScottPlot.WPF;
using System.Globalization;
using System.Security;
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
using System.Windows.Threading;

namespace RandomWalk
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly DispatcherTimer _timer;
        private readonly Random _rng = new Random();

        private bool _running = false;

        // Model State
        private double _pUp = 0.5;
        private double _t = 0.0; // seconds
        private double _x = 0.0; // position

        // Data buffers
        private readonly List<double> _ts = new();
        private readonly List<double> _xs = new();

        // ScottPlot plottable
        private ScottPlot.Plottables.Scatter _scatter;

        private const double Dt = 0.25; // seconds per step
        public MainWindow()
        {
            InitializeComponent();

            // 0.25 seconds tick
            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(Dt)
            };
            _timer.Tick += (_, __) => StepAndRedraw();

            // Initialize plot once
            InitPlot();
        }

        private void InitPlot()
        {
            // Start with initial point at (0,0)
            _ts.Clear();
            _xs.Clear();
            _t = 0.0;
            _x = 0.0;

            _ts.Add(_t);
            _xs.Add(_x);

            var plt = RWMainPlot.Plot;
            plt.Clear();
            var scat = plt.Add.Scatter(_ts.ToArray(), _xs.ToArray());
            scat.LineWidth = 2;
            scat.MarkerSize = 3;
            plt.Axes.AutoScale();

            plt.Title("Random Walk: Position vs Time");
            plt.Axes.Title.Label.Bold = false;
            plt.Axes.Title.Label.FontName = "Times New Roman";
            plt.Axes.Title.Label.FontSize = 20;

            plt.XLabel("Time (s)");
            plt.Axes.Left.Label.FontName = "Times New Roman";
            plt.Axes.Left.Label.Bold = false;
            plt.Axes.Left.Label.FontSize = 18;

            plt.YLabel("Position");
            plt.Axes.Bottom.Label.FontName = "Times New Roman";
            plt.Axes.Bottom.Label.Bold = false;
            plt.Axes.Bottom.Label.FontSize = 18;


            RWMainPlot.Refresh();
        }

        private void StartStopBtn_Click(object sender, RoutedEventArgs e)
        {
            if(!_running)
            {
                _pUp = ReadPFromComboBoxOrThrow();
                PComboBox.IsEnabled = false; // lock dropdown while running

                // start fresh
                // InitPlot();

                _timer.Start();
                _running = true;
                StartStopBtn.Content = "Stop";
            } else
            {
                // STOP
                _timer.Stop();
                _running = false;
                StartStopBtn.Content = "Start";
                PComboBox.IsEnabled = true; // unlock dropdown
            }
        }

        private double ReadPFromComboBoxOrThrow()
        {
            object selected = PComboBox.SelectedItem;

            if (selected is ComboBoxItem cbi)
                selected = cbi.Content;

            if (selected is null)
                throw new InvalidOperationException("Please select P (probability of up) from the dropdown.");

            string s = Convert.ToString(selected, CultureInfo.InvariantCulture) ?? "";
            if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double p))
                throw new InvalidOperationException("Selected P is not a valid floating-point number.");

            if (p < 0.0 || p > 1.0)
                throw new InvalidOperationException("P must be between 0 and 1.");

            return p;
        }

        private void StepAndRedraw()
        {
            // One step every 0.25 seconds
            // x_{n+1} = x_n + 1 with prob P, else x_n - 1
            double u = _rng.NextDouble();
            _x += (u < _pUp) ? 1.0 : -1.0;
            _t += Dt;

            _ts.Add(_t);
            _xs.Add(_x);

            // redraw
            var plt = RWMainPlot.Plot;
            plt.Clear();

            var scat = plt.Add.Scatter(_ts.ToArray(), _xs.ToArray());
            scat.LineWidth = 2;
            scat.MarkerSize = 3;

            plt.Axes.AutoScale();
            RWMainPlot.Refresh();
        }

        private void ResetBtn_Click(object sender, RoutedEventArgs e)
        {
            _timer.Stop();
            _running = false;

            StartStopBtn.Content = "Start";
            PComboBox.IsEnabled = true;

            SetDefaultP(0.5);

            _t = 0.0;
            _x = 0.0;

            _ts.Clear();
            _xs.Clear();

            var plt = RWMainPlot.Plot;
            plt.Clear();
            plt.Title("Random Walk: Position vs Time");
            plt.XLabel("Time (s)");
            plt.YLabel("Position");
            plt.Axes.Title.Label.FontName = "Times New Roman";
            plt.Axes.Bottom.Label.FontName = "Times New Roman";
            plt.Axes.Left.Label.FontName = "Times New Roman";
            plt.Axes.Title.Label.Bold = false;
            plt.Axes.Left.Label.Bold = false;
            plt.Axes.Bottom.Label.Bold = false;

            RWMainPlot.Refresh();
        }
        private void SetDefaultP(double defaultP)
        {
            foreach (var item in PComboBox.Items)
            {
                object value = item is ComboBoxItem cbi ? cbi.Content : item;

                if (value != null &&
                    double.TryParse(value.ToString(),
                                    System.Globalization.NumberStyles.Float,
                                    System.Globalization.CultureInfo.InvariantCulture,
                                    out double p) &&
                    Math.Abs(p - defaultP) < 1e-12)
                {
                    PComboBox.SelectedItem = item;
                    return;
                }
            }

            // fallback
            PComboBox.SelectedIndex = -1;
        }
    }
}