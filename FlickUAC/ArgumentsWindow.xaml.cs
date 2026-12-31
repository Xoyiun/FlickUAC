using System.Windows;

namespace FlickUAC
{
    public partial class ArgumentsWindow : Window
    {
        public string Arguments => ArgumentsBox.Text.Trim();

        public ArgumentsWindow(string executablePath, string arguments)
        {
            InitializeComponent();
            PathText.Text = executablePath;
            ArgumentsBox.Text = arguments;
            ArgumentsBox.CaretIndex = arguments.Length;
            Loaded += (_, _) => ArgumentsBox.Focus();
        }

        private void Ok_Click(object sender, RoutedEventArgs e) => DialogResult = true;
    }
}
