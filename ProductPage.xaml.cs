using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Laba10
{
    /// <summary>
    /// Логика взаимодействия для ProductPage.xaml
    /// </summary>
    public partial class ProductPage : Page
    {
        List<OrderProduct> selectedOrderProducts = new List<OrderProduct>(); // позиции заказа
        List<Product> selectedProducts = new List<Product>(); // выбранные товары
        private int newOrderID; // номер нового заказа
        private User currentUser; // кто сейчас вошёл (null для гостя)

        public ProductPage(User user)
        {
            InitializeComponent();

            currentUser = user;

            if (user == null)
            {
                FIOTB.Text = "Гость";
                RoleTB.Text = "Гость";
            }
            else
            {
                FIOTB.Text = user.UserSurname + " " + user.UserName + " " + user.UserPatronymic;
                switch (user.UserRole)
                {
                    case 1:
                        RoleTB.Text = "Клиент";
                        break;
                    case 2:
                        RoleTB.Text = "Менеджер";
                        break;
                    case 3:
                        RoleTB.Text = "Администратор";
                        break;
                }
            }

            var allOrders = Губайдуллин41Entities.GetContext().Order.ToList();
            newOrderID = allOrders.Count == 0 ? 1 : allOrders.Max(p => p.OrderID) + 1;

            ComboType.SelectedIndex = 0;
            UpdateProduct();
        }

        private void UpdateProduct()
        {
            var currentProducts = Губайдуллин41Entities.GetContext().Product.ToList();

            if (ComboType.SelectedIndex == 0)
            {
                currentProducts = currentProducts.Where(p => p.ProductDiscountAmount >= 0 && p.ProductDiscountAmount <= 100).ToList();
            }
            if (ComboType.SelectedIndex == 1)
            {
                currentProducts = currentProducts.Where(p => p.ProductDiscountAmount >= 0 && p.ProductDiscountAmount < 10).ToList();
            }
            if (ComboType.SelectedIndex == 2)
            {
                currentProducts = currentProducts.Where(p => p.ProductDiscountAmount >= 10 && p.ProductDiscountAmount < 15).ToList();
            }
            if (ComboType.SelectedIndex == 3)
            {
                currentProducts = currentProducts.Where(p => p.ProductDiscountAmount >= 15 && p.ProductDiscountAmount <= 100).ToList();
            }

            // реализуем поиск данных в ListView при вводе текста
            currentProducts = currentProducts.Where(p => p.ProductName.ToLower().Contains(TBoxSearch.Text.ToLower())).ToList();

            // реализуем сортировку по убыванию
            if (RbuttonDown.IsChecked.Value)
            {
                currentProducts = currentProducts.OrderByDescending(p => p.ProductCost).ToList();
            }

            // реализуем сортировку по возрастанию
            if (RButtonUp.IsChecked.Value)
            {
                currentProducts = currentProducts.OrderBy(p => p.ProductCost).ToList();
            }

            // отображаем итоги поиска, фильтрации и сортировки
            ProductListView.ItemsSource = currentProducts;

            // количество выведенных товаров из общего количества
            TBCount.Text = "кол-во " + currentProducts.Count + " из " + Губайдуллин41Entities.GetContext().Product.Count();
        }

        private void ComboType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateProduct();
        }

        private void RButtonUp_Checked(object sender, RoutedEventArgs e)
        {
            UpdateProduct();
        }

        private void RbuttonDown_Checked(object sender, RoutedEventArgs e)
        {
            UpdateProduct();
        }

        private void TBoxSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateProduct();
        }

        private void OrderBtn_Click(object sender, RoutedEventArgs e)
        {
            if (selectedOrderProducts.Count == 0)
            {
                MessageBox.Show("Корзина пуста");
                OrderBtn.Visibility = Visibility.Collapsed;
                return;
            }

            OrderWindow orderWindow = new OrderWindow(selectedOrderProducts, selectedProducts, FIOTB.Text, currentUser);
            orderWindow.ShowDialog(); // модальное окно заказа

            // после закрытия окна: если заказ пуст (сохранён или всё удалено)
            if (selectedOrderProducts.Count == 0)
            {
                OrderBtn.Visibility = Visibility.Collapsed;
                selectedProducts.Clear();
                var allOrders = Губайдуллин41Entities.GetContext().Order.ToList();
                newOrderID = allOrders.Count == 0 ? 1 : allOrders.Max(p => p.OrderID) + 1;
            }
        }

        private void MenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (ProductListView.SelectedIndex >= 0)
            {
                Product prod = ProductListView.SelectedItem as Product;
                OrderProduct selectedOP = selectedOrderProducts.FirstOrDefault(p => p.ProductArticleNumber == prod.ProductArticleNumber);

                if (selectedOP == null)
                {
                    // создаём новую позицию заказа
                    OrderProduct newOrderProd = new OrderProduct();
                    newOrderProd.OrderID = newOrderID;
                    newOrderProd.ProductArticleNumber = prod.ProductArticleNumber;
                    newOrderProd.Quantity = 1;
                    selectedOrderProducts.Add(newOrderProd);

                    prod.Quantity = 1;
                    selectedProducts.Add(prod);
                }
                else
                {
                    // увеличиваем количество уже добавленного товара
                    selectedOP.Quantity++;

                    Product cartProduct = selectedProducts.FirstOrDefault(p => p.ProductArticleNumber == prod.ProductArticleNumber);
                    if (cartProduct != null)
                    {
                        cartProduct.Quantity = selectedOP.Quantity;
                    }
                    else
                    {
                        prod.Quantity = selectedOP.Quantity;
                        selectedProducts.Add(prod);
                    }
                }

                OrderBtn.Visibility = Visibility.Visible; // показываем кнопку просмотра заказа
                ProductListView.SelectedIndex = -1; // снимаем выделение
            }
        }
    }
}
