using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace UP02_Butakov_BuildMaterials.Pages
{
    public partial class AuthPage : Page
    {
        public AuthPage()
        {
            InitializeComponent();
        }

        private MainWindow GetMainWindow()
        {
            return (MainWindow)Application.Current.MainWindow;
        }

        private void ButtonLogin_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginBox.Text.Trim();
            string password = PasswordField.Password;

            if (login == "" || password == "")
            {
                Dialogs.Warning("Введите логин и пароль. Логин и пароль можно получить у администратора системы.");
                return;
            }

            try
            {
                Users user = Core.Context.Users.FirstOrDefault(u => u.Login == login && u.Password == password);
                if (user == null)
                {
                    Dialogs.Error("Неверный логин или пароль. Проверьте правильность ввода и повторите попытку.");
                    return;
                }

                Session.CurrentUser = user;
                MainWindow main = GetMainWindow();
                main.UpdateSessionInfo();
                main.MainFrame.Navigate(new ProductsListPage());
            }
            catch (Exception ex)
            {
                Dialogs.Error("Ошибка при подключении к базе данных: " + ex.Message);
            }
        }

        private void ButtonGuest_Click(object sender, RoutedEventArgs e)
        {
            Session.CurrentUser = null;
            MainWindow main = GetMainWindow();
            main.UpdateSessionInfo();
            main.MainFrame.Navigate(new ProductsListPage());
        }
    }
}
