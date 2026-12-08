using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using Microsoft.Win32;

namespace UP02_Butakov_BikeShop
{
    public partial class ProductEditWindow : Window
    {
        private Products _product;
        private bool _isEdit;
        private string _newPhotoFile;

        public ProductEditWindow(Products product)
        {
            InitializeComponent();
            _product = product;
            _isEdit = product != null;
            Title = _isEdit ? "Редактирование товара" : "Добавление товара";
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            CategoryBox.ItemsSource = Core.Context.Categories.OrderBy(c => c.Name).ToList();
            SupplierBox.ItemsSource = Core.Context.Suppliers.OrderBy(s => s.Name).ToList();
            UnitBox.ItemsSource = Core.Context.Units.OrderBy(u => u.Name).ToList();

            if (_isEdit)
            {
                IdRow.Visibility = Visibility.Visible;
                IdBox.Text = _product.ID.ToString();
                NameBox.Text = _product.Name;
                DescriptionBox.Text = _product.Description;
                ManufacturerBox.Text = _product.Manufacturers.Name;
                CategoryBox.SelectedItem = _product.Categories;
                SupplierBox.SelectedItem = _product.Suppliers;
                UnitBox.SelectedItem = _product.Units;
                PriceBox.Text = _product.Cost.ToString("N2");
                QuantityBox.Text = _product.Quantity.ToString();
                DiscountBox.Text = _product.Discount.ToString();
                PhotoImage.Source = LoadPhoto(_product.Photo);
            }
            else
            {
                IdRow.Visibility = Visibility.Collapsed;
                PhotoImage.Source = LoadPhoto(null);
            }
        }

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

        private void ButtonPhoto_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "Изображения (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png";
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                string imagesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
                if (!Directory.Exists(imagesDir))
                {
                    Directory.CreateDirectory(imagesDir);
                }

                BitmapImage source = new BitmapImage();
                source.BeginInit();
                source.CacheOption = BitmapCacheOption.OnLoad;
                source.UriSource = new Uri(dialog.FileName);
                source.EndInit();

                // Ограничение на размер фото 300x200: при необходимости уменьшаем с сохранением пропорций
                double scale = Math.Min(300.0 / source.PixelWidth, 200.0 / source.PixelHeight);
                BitmapSource result;
                if (scale < 1)
                {
                    TransformedBitmap scaled = new TransformedBitmap(source, new ScaleTransform(scale, scale));
                    result = scaled;
                }
                else
                {
                    result = source;
                }

                string fileName = "product_" + DateTime.Now.ToString("yyyyMMddHHmmssfff") + ".jpg";
                string destPath = Path.Combine(imagesDir, fileName);

                JpegBitmapEncoder encoder = new JpegBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(result));
                using (FileStream stream = new FileStream(destPath, FileMode.Create))
                {
                    encoder.Save(stream);
                }

                _newPhotoFile = fileName;
                PhotoImage.Source = result;
            }
            catch (Exception ex)
            {
                Dialogs.Error("Не удалось загрузить изображение: " + ex.Message);
            }
        }

        private bool ValidateInput()
        {
            if (NameBox.Text.Trim() == "")
            {
                Dialogs.Warning("Укажите наименование товара.");
                return false;
            }
            if (CategoryBox.SelectedItem == null)
            {
                Dialogs.Warning("Выберите категорию товара из списка.");
                return false;
            }
            if (SupplierBox.SelectedItem == null)
            {
                Dialogs.Warning("Выберите поставщика из списка.");
                return false;
            }
            if (UnitBox.SelectedItem == null)
            {
                Dialogs.Warning("Выберите единицу измерения из списка.");
                return false;
            }
            if (ManufacturerBox.Text.Trim() == "")
            {
                Dialogs.Warning("Укажите производителя товара.");
                return false;
            }

            decimal price;
            if (!decimal.TryParse(PriceBox.Text.Trim(), out price) || price < 0)
            {
                Dialogs.Warning("Цена указана неверно. Введите неотрицательное число, допускаются сотые части (например 19775,50).");
                return false;
            }

            int quantity;
            if (!int.TryParse(QuantityBox.Text.Trim(), out quantity) || quantity < 0)
            {
                Dialogs.Warning("Количество указано неверно. Введите целое неотрицательное число.");
                return false;
            }

            int discount;
            if (!int.TryParse(DiscountBox.Text.Trim(), out discount) || discount < 0 || discount > 100)
            {
                Dialogs.Warning("Скидка указана неверно. Введите целое число от 0 до 100.");
                return false;
            }

            return true;
        }

        private void ButtonSave_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateInput())
            {
                return;
            }

            try
            {
                string manufacturerName = ManufacturerBox.Text.Trim();
                Manufacturers manufacturer = Core.Context.Manufacturers.FirstOrDefault(m => m.Name == manufacturerName);
                if (manufacturer == null)
                {
                    manufacturer = new Manufacturers { Name = manufacturerName };
                    Core.Context.Manufacturers.AddObject(manufacturer);
                }

                decimal price = decimal.Parse(PriceBox.Text.Trim());
                price = Math.Round(price, 2);
                int quantity = int.Parse(QuantityBox.Text.Trim());
                int discount = int.Parse(DiscountBox.Text.Trim());

                string description = DescriptionBox.Text.Trim();
                string oldPhoto = _isEdit ? _product.Photo : null;
                string photo = oldPhoto;
                if (_newPhotoFile != null)
                {
                    photo = _newPhotoFile;
                }

                if (!_isEdit)
                {
                    _product = new Products();
                    // Артикул генерируется автоматически и проверяется на уникальность
                    string article;
                    do
                    {
                        article = "P" + DateTime.Now.Ticks.ToString("X6").Substring(0, 6);
                    } while (Core.Context.Products.Any(p => p.ArticleNumber == article));
                    _product.ArticleNumber = article;
                    Core.Context.Products.AddObject(_product);
                }

                _product.Name = NameBox.Text.Trim();
                _product.Description = description == "" ? null : description;
                _product.CategoryID = ((Categories)CategoryBox.SelectedItem).ID;
                _product.ManufacturerID = manufacturer.ID;
                _product.SupplierID = ((Suppliers)SupplierBox.SelectedItem).ID;
                _product.UnitID = ((Units)UnitBox.SelectedItem).ID;
                _product.Cost = price;
                _product.Discount = discount;
                _product.Quantity = quantity;
                _product.Photo = photo;

                Core.Context.SaveChanges();

                // При замене изображения старое фото удаляется из папки приложения
                if (_newPhotoFile != null && oldPhoto != null && oldPhoto != _newPhotoFile)
                {
                    string oldPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", oldPhoto);
                    if (File.Exists(oldPath))
                    {
                        File.Delete(oldPath);
                    }
                }

                Dialogs.Info(_isEdit ? "Товар успешно обновлен." : "Товар успешно добавлен.");
                Close();
            }
            catch (Exception ex)
            {
                Dialogs.Error("Не удалось сохранить товар: " + ex.Message);
            }
        }

        private void ButtonCancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
