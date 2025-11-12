using System;
using System.Windows;
using System.Windows.Media.Animation;

namespace PCOptimizer.App.Views
{
    public partial class UpdateProgressWindow : Window
    {
        private const double CircleCircumference = 377.0; // 2 * π * r (r = 60)

        public UpdateProgressWindow()
        {
            InitializeComponent();
        }

        public void UpdateProgress(int percentage)
        {
            // Update percentage text
            PercentageText.Text = $"{percentage}%";

            // Calculate progress arc
            double offset = CircleCircumference - (CircleCircumference * percentage / 100.0);

            // Animate the progress circle
            var animation = new DoubleAnimation
            {
                To = offset,
                Duration = TimeSpan.FromMilliseconds(300),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            ProgressCircle.BeginAnimation(System.Windows.Shapes.Shape.StrokeDashOffsetProperty, animation);

            // Update status text based on progress
            if (percentage < 25)
            {
                StatusText.Text = "⚡ Initializing download...";
            }
            else if (percentage < 50)
            {
                StatusText.Text = "📦 Downloading update files...";
            }
            else if (percentage < 75)
            {
                StatusText.Text = "🔄 Extracting files...";
            }
            else if (percentage < 100)
            {
                StatusText.Text = "✨ Finalizing installation...";
            }
            else
            {
                StatusText.Text = "✅ Update completed successfully!";
            }
        }
    }
}
