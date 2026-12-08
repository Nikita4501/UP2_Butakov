using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace UP02_Butakov_BuildMaterials
{
    public partial class OrderEditWindow : Window
    {
        private Orders _order;
        private bool _isEdit;

        public OrderEditWindow(Orders order)
        {
            InitializeComponent();
            _order = order;
            _isEdit = order != null;
            Title = _isEdit ? "Редактирование заказа" : "Добавление заказа";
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

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            StatusBox.ItemsSource = Core.Context.OrderStatuses.OrderBy(s => s.ID).ToList();
            PointBox.ItemsSource = Core.Context.PickupPoints.OrderBy(p => p.ID).ToList();

            if (_isEdit)
            {
                IdRow.Visibility = Visibility.Visible;
                IdBox.Text = _order.ID.ToString();
                ArticlesBox.Text = GetArticles(_order);
                StatusBox.SelectedItem = _order.OrderStatuses;
                PointBox.SelectedItem = _order.PickupPoints;
                OrderDatePicker.SelectedDate = _order.OrderDate;
                DeliveryDatePicker.SelectedDate = _order.DeliveryDate;
            }
            else
            {
                IdRow.Visibility = Visibility.Collapsed;
            }
        }

        // Разбирает строку «артикул, количество, ...» в пары товар-количество
        private List<KeyValuePair<Products, int>> ParseArticles(string text, out string error)
        {
            error = null;
            List<KeyValuePair<Products, int>> result = new List<KeyValuePair<Products, int>>();

            string[] parts = text.Split(',');
            if (parts.Length < 2 || parts.Length % 2 != 0)
            {
                error = "Артикул заказа должен содержать пары «артикул, количество», например: PMEZMH, 2, BPV4MM, 2.";
                return null;
            }

            for (int i = 0; i < parts.Length; i += 2)
            {
                string article = parts[i].Trim();
                string countText = parts[i + 1].Trim();

                if (article == "" || countText == "")
                {
                    error = "В строке артикула есть пустое значение. Укажите пары «артикул, количество» через запятую.";
                    return null;
                }

                Products product = Core.Context.Products.FirstOrDefault(p => p.ArticleNumber == article);
                if (product == null)
                {
                    error = "Товар с артикулом «" + article + "» не найден в базе данных. Проверьте правильность артикула.";
                    return null;
                }

                int count;
                if (!int.TryParse(countText, out count) || count <= 0)
                {
                    error = "Количество «" + countText + "» указано неверно. Введите целое число больше нуля.";
                    return null;
                }

                result.Add(new KeyValuePair<Products, int>(product, count));
            }

            return result;
        }

        private bool ValidateInput(out List<KeyValuePair<Products, int>> items)
        {
            items = null;

            string error;
            items = ParseArticles(ArticlesBox.Text, out error);
            if (error != null)
            {
                Dialogs.Warning(error);
                return false;
            }

            if (StatusBox.SelectedItem == null)
            {
                Dialogs.Warning("Выберите статус заказа из списка.");
                return false;
            }
            if (PointBox.SelectedItem == null)
            {
                Dialogs.Warning("Выберите адрес пункта выдачи из списка.");
                return false;
            }
            if (OrderDatePicker.SelectedDate == null)
            {
                Dialogs.Warning("Укажите дату заказа.");
                return false;
            }
            if (DeliveryDatePicker.SelectedDate != null && DeliveryDatePicker.SelectedDate < OrderDatePicker.SelectedDate)
            {
                Dialogs.Warning("Дата выдачи не может быть раньше даты заказа.");
                return false;
            }

            return true;
        }

        private void ButtonSave_Click(object sender, RoutedEventArgs e)
        {
            List<KeyValuePair<Products, int>> items;
            if (!ValidateInput(out items))
            {
                return;
            }

            try
            {
                if (!_isEdit)
                {
                    _order = new Orders();
                    // Код для получения вычисляется автоматически: максимум + 1
                    _order.ReceiveCode = Core.Context.Orders.Any()
                        ? Core.Context.Orders.Max(o => o.ReceiveCode) + 1
                        : 901;
                    Core.Context.Orders.AddObject(_order);
                }
                else
                {
                    List<OrderProducts> oldItems = _order.OrderProducts.ToList();
                    foreach (OrderProducts op in oldItems)
                    {
                        Core.Context.OrderProducts.DeleteObject(op);
                    }
                }

                _order.OrderDate = OrderDatePicker.SelectedDate.Value;
                _order.DeliveryDate = DeliveryDatePicker.SelectedDate;
                _order.PickupPointID = ((PickupPoints)PointBox.SelectedItem).ID;
                _order.StatusID = ((OrderStatuses)StatusBox.SelectedItem).ID;

                foreach (KeyValuePair<Products, int> pair in items)
                {
                    _order.OrderProducts.Add(new OrderProducts { Products = pair.Key, Count = pair.Value });
                }

                Core.Context.SaveChanges();

                Dialogs.Info(_isEdit ? "Заказ успешно обновлен." : "Заказ успешно добавлен.");
                Close();
            }
            catch (Exception ex)
            {
                Dialogs.Error("Не удалось сохранить заказ: " + ex.Message);
            }
        }

        private void ButtonCancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
