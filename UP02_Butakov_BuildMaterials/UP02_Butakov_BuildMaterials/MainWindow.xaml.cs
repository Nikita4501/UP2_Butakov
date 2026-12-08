using System.Windows;
using System.Windows.Controls;

namespace UP02_Butakov_BuildMaterials
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            UpdateSessionInfo();
            MainFrame.Navigate(new Pages.AuthPage());
        }

        public void UpdateSessionInfo()
        {
            UserFioText.Text = Session.FIO;
            ButtonLogout.Visibility = Session.CurrentUser != null ? Visibility.Visible : Visibility.Hidden;
        }

        public void Logout()
        {
            Session.CurrentUser = null;
            UpdateSessionInfo();
            MainFrame.Navigate(new Pages.AuthPage());
        }

        private void MainFrame_Navigated(object sender, System.Windows.Navigation.NavigationEventArgs e)
        {
            Page page = MainFrame.Content as Page;
            if (page != null)
            {
                TitleText.Text = page.Title ?? "СтройМатериалы";
            }
            if (MainFrame.Content is Pages.AuthPage)
            {
                while (MainFrame.CanGoBack)
                {
                    MainFrame.RemoveBackEntry();
                }
            }
            ButtonBack.Visibility = MainFrame.CanGoBack ? Visibility.Visible : Visibility.Hidden;
        }

        private void ButtonBack_Click(object sender, RoutedEventArgs e)
        {
            if (MainFrame.CanGoBack)
            {
                MainFrame.GoBack();
            }
        }

        private void ButtonLogout_Click(object sender, RoutedEventArgs e)
        {
            if (Dialogs.Confirm("Вы уверены, что хотите выйти из учетной записи?"))
            {
                Logout();
            }
        }
    }
}
