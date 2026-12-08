using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Documents;
using System.IO;

namespace UP02_Butakov_BikeShop.Pages
{
    public partial class ProductsListPage : Page
    {
        private List<Products> _allProducts;

        public ProductsListPage()
        {
            InitializeComponent();
        }

        private bool IsStaff
        {
            get { return Session.IsManager || Session.IsAdmin; }
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            ToolsPanel.Visibility = IsStaff ? Visibility.Visible : Visibility.Collapsed;
            ButtonAddProduct.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;

            if (SortBox.Items.Count == 0)
            {
                SortBox.Items.Add("Без сортировки");
                SortBox.Items.Add("Цена (по возрастанию)");
                SortBox.Items.Add("Цена (по убыванию)");
                SortBox.Items.Add("Количество на складе (по возрастанию)");
                SortBox.Items.Add("Количество на складе (по убыванию)");
                SortBox.Items.Add("Скидка (по возрастанию)");
                SortBox.Items.Add("Скидка (по убыванию)");
                SortBox.SelectedIndex = 0;

                FilterBox.Items.Add("Все диапазоны");
                FilterBox.Items.Add("0-11,99%");
                FilterBox.Items.Add("12-18,99%");
                FilterBox.Items.Add("19% и более");
                FilterBox.SelectedIndex = 0;
            }

            LoadProducts();
        }

        private void LoadProducts()
        {
            try
            {
                _allProducts = Core.Context.Products.OrderBy(p => p.ID).ToList();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                Dialogs.Error("Не удалось загрузить список товаров из базы данных: " + ex.Message);
            }
        }

        private void ApplyFilters()
        {
            if (_allProducts == null)
            {
                return;
            }

            IEnumerable<Products> items = _allProducts;

            if (IsStaff)
            {
                string query = SearchBox.Text.Trim().ToLower();
                if (query != "")
                {
                    items = items.Where(p =>
                        (p.ArticleNumber + " " + p.Name + " " + p.Description + " " +
                         p.Categories.Name + " " + p.Manufacturers.Name + " " +
                         p.Suppliers.Name + " " + p.Units.Name).ToLower().Contains(query));
                }

                switch (FilterBox.SelectedIndex)
                {
                    case 1:
                        items = items.Where(p => p.Discount <= 11);
                        break;
                    case 2:
                        items = items.Where(p => p.Discount >= 12 && p.Discount <= 18);
                        break;
                    case 3:
                        items = items.Where(p => p.Discount >= 19);
                        break;
                }

                switch (SortBox.SelectedIndex)
                {
                    case 1:
                        items = items.OrderBy(p => p.Cost);
                        break;
                    case 2:
                        items = items.OrderByDescending(p => p.Cost);
                        break;
                    case 3:
                        items = items.OrderBy(p => p.Quantity);
                        break;
                    case 4:
                        items = items.OrderByDescending(p => p.Quantity);
                        break;
                    case 5:
                        items = items.OrderBy(p => p.Discount);
                        break;
                    case 6:
                        items = items.OrderByDescending(p => p.Discount);
                        break;
                    default:
                        items = items.OrderBy(p => p.ID);
                        break;
                }
            }

            RenderProducts(items.ToList());
        }

        private void RenderProducts(List<Products> items)
        {
            ProductsPanel.Children.Clear();

            SolidColorBrush discountBrush = (SolidColorBrush)FindResource("DiscountBrush");
            SolidColorBrush grayBrush = (SolidColorBrush)FindResource("RowGrayBrush");
            SolidColorBrush redBrush = (SolidColorBrush)FindResource("PriceRedBrush");

            foreach (Products p in items)
            {
                Border card = new Border();
                card.CornerRadius = new CornerRadius(4);
                card.Margin = new Thickness(0, 0, 0, 10);
                card.Padding = new Thickness(10);
                card.BorderBrush = (SolidColorBrush)FindResource("SecondaryBrush");
                card.BorderThickness = new Thickness(1);

                if (p.Quantity == 0)
                {
                    card.Background = grayBrush;
                }
                else if (p.Discount > 15)
                {
                    card.Background = discountBrush;
                }
                else
                {
                    card.Background = Brushes.White;
                }

                Grid grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(160) });

                Image photo = new Image();
                photo.Width = 100;
                photo.Height = 100;
                photo.Stretch = Stretch.Uniform;
                photo.VerticalAlignment = VerticalAlignment.Top;
                photo.Margin = new Thickness(0, 0, 10, 0);
                photo.Source = LoadPhoto(p.Photo);
                Grid.SetColumn(photo, 0);

                StackPanel info = new StackPanel();
                Grid.SetColumn(info, 1);

                TextBlock header = new TextBlock();
                header.Text = p.Categories.Name + " | " + p.Name;
                header.FontWeight = FontWeights.Bold;
                header.TextWrapping = TextWrapping.Wrap;
                info.Children.Add(header);

                TextBlock description = new TextBlock();
                description.Text = "Описание товара: " + p.Description;
                description.TextWrapping = TextWrapping.Wrap;
                description.Margin = new Thickness(0, 6, 0, 0);
                description.FontSize = 12;
                info.Children.Add(description);

                TextBlock manufacturer = new TextBlock();
                manufacturer.Text = "Производитель: " + p.Manufacturers.Name;
                manufacturer.Margin = new Thickness(0, 6, 0, 0);
                info.Children.Add(manufacturer);

                TextBlock supplier = new TextBlock();
                supplier.Text = "Поставщик: " + p.Suppliers.Name;
                supplier.Margin = new Thickness(0, 2, 0, 0);
                info.Children.Add(supplier);

                StackPanel priceRow = new StackPanel();
                priceRow.Orientation = Orientation.Horizontal;
                priceRow.Margin = new Thickness(0, 6, 0, 0);
                if (p.Discount > 0)
                {
                    TextBlock oldPrice = new TextBlock();
                    oldPrice.Text = "Цена: " + p.Cost.ToString("N2") + " руб.";
                    oldPrice.Foreground = redBrush;
                    oldPrice.TextDecorations = TextDecorations.Strikethrough;
                    oldPrice.Margin = new Thickness(0, 0, 10, 0);
                    priceRow.Children.Add(oldPrice);

                    decimal finalPrice = p.Cost * (100 - p.Discount) / 100;
                    TextBlock finalText = new TextBlock();
                    finalText.Text = finalPrice.ToString("N2") + " руб.";
                    finalText.FontWeight = FontWeights.Bold;
                    priceRow.Children.Add(finalText);
                }
                else
                {
                    TextBlock price = new TextBlock();
                    price.Text = "Цена: " + p.Cost.ToString("N2") + " руб.";
                    priceRow.Children.Add(price);
                }
                info.Children.Add(priceRow);

                TextBlock unit = new TextBlock();
                unit.Text = "Единица измерения: " + p.Units.Name;
                unit.Margin = new Thickness(0, 6, 0, 0);
                info.Children.Add(unit);

                TextBlock quantity = new TextBlock();
                quantity.Text = "Количество на складе: " + p.Quantity;
                quantity.Margin = new Thickness(0, 2, 0, 0);
                info.Children.Add(quantity);

                StackPanel right = new StackPanel();
                Grid.SetColumn(right, 2);

                TextBlock discountTitle = new TextBlock();
                discountTitle.Text = "Действующая скидка";
                discountTitle.HorizontalAlignment = HorizontalAlignment.Center;
                discountTitle.TextAlignment = TextAlignment.Center;
                discountTitle.TextWrapping = TextWrapping.Wrap;
                right.Children.Add(discountTitle);

                TextBlock discountValue = new TextBlock();
                discountValue.Text = p.Discount + "%";
                discountValue.FontSize = 22;
                discountValue.FontWeight = FontWeights.Bold;
                discountValue.HorizontalAlignment = HorizontalAlignment.Center;
                discountValue.Margin = new Thickness(0, 4, 0, 0);
                right.Children.Add(discountValue);

                if (Session.IsAdmin)
                {
                    Button deleteButton = new Button();
                    deleteButton.Content = "Удалить";
                    deleteButton.Height = 28;
                    deleteButton.Margin = new Thickness(0, 10, 0, 0);
                    deleteButton.ToolTip = "Удалить товар";
                    Products current = p;
                    deleteButton.Click += delegate { DeleteProduct(current); };
                    right.Children.Add(deleteButton);
                }

                grid.Children.Add(photo);
                grid.Children.Add(info);
                grid.Children.Add(right);
                card.Child = grid;

                if (Session.IsAdmin)
                {
                    card.Cursor = Cursors.Hand;
                    card.ToolTip = "Нажмите, чтобы отредактировать товар";
                    Products current = p;
                    card.MouseLeftButtonUp += delegate { OpenEditWindow(current); };
                }

                ProductsPanel.Children.Add(card);
            }
        }

        // Фото хранится в папке приложения; при отсутствии используется картинка-заглушка picture.png из ресурсов
        private ImageSource LoadPhoto(string photo)
        {
            try
            {
                if (!string.IsNullOrEmpty(photo))
                {
                    string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", photo);
                    if (File.Exists(path))
                    {
                        BitmapImage bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.CacheOption = BitmapCacheOption.OnLoad;
                        bmp.UriSource = new Uri(path);
                        bmp.EndInit();
                        return bmp;
                    }
                }
            }
            catch
            {
            }
            return new BitmapImage(new Uri("pack://application:,,,/Images/picture.png"));
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void SortBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void FilterBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void ButtonOrders_Click(object sender, RoutedEventArgs e)
        {
            MainWindow main = (MainWindow)Application.Current.MainWindow;
            main.MainFrame.Navigate(new OrdersPage());
        }

        private void ButtonAddProduct_Click(object sender, RoutedEventArgs e)
        {
            OpenEditWindow(null);
        }

        // Нельзя открыть более одного окна редактирования товара одновременно
        private void OpenEditWindow(Products product)
        {
            ProductEditWindow existing = Application.Current.Windows.OfType<ProductEditWindow>().FirstOrDefault();
            if (existing != null)
            {
                existing.Activate();
                return;
            }

            ProductEditWindow window = new ProductEditWindow(product);
            window.Owner = Window.GetWindow(this);
            window.Closed += delegate { LoadProducts(); };
            window.ShowDialog();
        }

        private void DeleteProduct(Products product)
        {
            if (!Dialogs.Confirm("Вы уверены, что хотите удалить товар «" + product.Name + "»?"))
            {
                return;
            }

            try
            {
                if (product.OrderProducts.Count > 0)
                {
                    Dialogs.Warning("Товар присутствует в заказах, поэтому его удаление запрещено.");
                    return;
                }

                Core.Context.Products.DeleteObject(product);
                Core.Context.SaveChanges();
                Dialogs.Info("Товар успешно удален.");
                LoadProducts();
            }
            catch (Exception ex)
            {
                Dialogs.Error("Не удалось удалить товар: " + ex.Message);
            }
        }
    }
}
