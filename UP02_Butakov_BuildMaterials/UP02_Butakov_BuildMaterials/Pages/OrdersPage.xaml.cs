using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace UP02_Butakov_BuildMaterials.Pages
{
    public partial class OrdersPage : Page
    {
        public OrdersPage()
        {
            InitializeComponent();
        }

        // Формирует строку «Артикул заказа» (пары артикул-количество) из состава заказа
        private string GetArticles(Orders order)
        {
            if (order.OrderProducts == null)
            {
                return "";
            }
            List<string> parts = new List<string>();
            foreach (OrderProducts op in order.OrderProducts)
            {
                parts.Add(op.Products.ArticleNumber + ", " + op.Count);
            }
            return string.Join(", ", parts.ToArray());
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            ButtonAddOrder.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            LoadOrders();
        }

        private void LoadOrders()
        {
            try
            {
                OrdersPanel.Children.Clear();

                var orders = Core.Context.Orders.OrderBy(o => o.ID).ToList();
                foreach (Orders order in orders)
                {
                    OrdersPanel.Children.Add(BuildOrderCard(order));
                }
            }
            catch (Exception ex)
            {
                Dialogs.Error("Не удалось загрузить список заказов из базы данных: " + ex.Message);
            }
        }

        private Border BuildOrderCard(Orders order)
        {
            Border card = new Border();
            card.CornerRadius = new CornerRadius(4);
            card.Margin = new Thickness(0, 0, 0, 10);
            card.Padding = new Thickness(10);
            card.Background = System.Windows.Media.Brushes.White;
            card.BorderBrush = (System.Windows.Media.SolidColorBrush)FindResource("AccentBrush");
            card.BorderThickness = new Thickness(1);

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });

            StackPanel left = new StackPanel();
            Grid.SetColumn(left, 0);

            TextBlock article = new TextBlock();
            article.Text = GetArticles(order);
            article.FontWeight = FontWeights.Bold;
            article.TextWrapping = TextWrapping.Wrap;
            left.Children.Add(article);

            TextBlock status = new TextBlock();
            status.Text = "Статус заказа: " + order.OrderStatuses.Name;
            status.Margin = new Thickness(0, 6, 0, 0);
            left.Children.Add(status);

            TextBlock address = new TextBlock();
            address.Text = "Адрес пункта выдачи: " + order.PickupPoints.Address;
            address.TextWrapping = TextWrapping.Wrap;
            address.Margin = new Thickness(0, 2, 0, 0);
            left.Children.Add(address);

            TextBlock orderDate = new TextBlock();
            orderDate.Text = "Дата заказа: " + order.OrderDate.ToString("dd.MM.yyyy");
            orderDate.Margin = new Thickness(0, 2, 0, 0);
            left.Children.Add(orderDate);

            StackPanel right = new StackPanel();
            Grid.SetColumn(right, 1);

            TextBlock deliveryDate = new TextBlock();
            deliveryDate.Text = "Дата доставки: " + (order.DeliveryDate != null ? order.DeliveryDate.Value.ToString("dd.MM.yyyy") : "—");
            deliveryDate.Margin = new Thickness(0, 0, 0, 8);
            right.Children.Add(deliveryDate);

            if (Session.IsAdmin)
            {
                Button deleteButton = new Button();
                deleteButton.Content = "Удалить";
                deleteButton.Height = 28;
                deleteButton.ToolTip = "Удалить заказ";
                Orders current = order;
                deleteButton.Click += delegate { DeleteOrder(current); };
                right.Children.Add(deleteButton);
            }

            grid.Children.Add(left);
            grid.Children.Add(right);
            card.Child = grid;

            if (Session.IsAdmin)
            {
                card.Cursor = Cursors.Hand;
                card.ToolTip = "Нажмите, чтобы отредактировать заказ";
                Orders current = order;
                card.MouseLeftButtonUp += delegate { OpenEditWindow(current); };
            }

            return card;
        }

        private void ButtonAddOrder_Click(object sender, RoutedEventArgs e)
        {
            OpenEditWindow(null);
        }

        // Нельзя открыть более одного окна редактирования заказа одновременно
        private void OpenEditWindow(Orders order)
        {
            OrderEditWindow existing = Application.Current.Windows.OfType<OrderEditWindow>().FirstOrDefault();
            if (existing != null)
            {
                existing.Activate();
                return;
            }

            OrderEditWindow window = new OrderEditWindow(order);
            window.Owner = Window.GetWindow(this);
            window.Closed += delegate { LoadOrders(); };
            window.ShowDialog();
        }

        private void DeleteOrder(Orders order)
        {
            if (!Dialogs.Confirm("Вы уверены, что хотите удалить заказ №" + order.ID + "?"))
            {
                return;
            }

            try
            {
                Core.Context.Orders.DeleteObject(order);
                Core.Context.SaveChanges();
                Dialogs.Info("Заказ успешно удален.");
                LoadOrders();
            }
            catch (Exception ex)
            {
                Dialogs.Error("Не удалось удалить заказ: " + ex.Message);
            }
        }
    }
}
