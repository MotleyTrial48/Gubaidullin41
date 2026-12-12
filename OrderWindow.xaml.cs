using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Laba10
{
    /// <summary>
    /// Логика взаимодействия для OrderWindow.xaml
    /// </summary>
    public partial class OrderWindow : Window
    {
        List<OrderProduct> selectedOrderProducts = new List<OrderProduct>();
        List<Product> selectedProducts = new List<Product>();
        private User currentUser; // кто оформляет заказ (null для гостя)

        public OrderWindow(List<OrderProduct> selectedOrderProducts, List<Product> selectedProducts, string FIO, User user)
        {
            InitializeComponent();
            currentUser = user;
            this.selectedOrderProducts = selectedOrderProducts;
            this.selectedProducts = selectedProducts;

            PickupCombo.ItemsSource = Губайдуллин41Entities.GetContext().PickupPoint.ToList(); // пункты выдачи из БД

            ClientTB.Text = user == null ? "" : FIO; // ФИО только у авторизованного
            TBOrderID.Text = selectedOrderProducts.First().OrderID.ToString(); // номер заказа

            ShoeListView.ItemsSource = selectedProducts;
            foreach (Product p in selectedProducts)
            {
                OrderProduct orderProduct = selectedOrderProducts.FirstOrDefault(q => q.ProductArticleNumber == p.ProductArticleNumber);
                if (orderProduct != null)
                    p.Quantity = orderProduct.Quantity; // количество берём из позиции заказа
            }

            OrderDP.Text = DateTime.Now.ToString(); // дата формирования
            OrderDP.IsEnabled = false;
            SetDeliveryDate();
            UpdateTotals();
        }

        private void SetDeliveryDate()
        {
            // если все товары есть на складе в количестве более 3 штук — 3 дня, иначе — 6 дней
            bool allInStock = selectedProducts.All(p => p.ProductQuantityInStock > 3 && p.Quantity <= p.ProductQuantityInStock);
            DeliveryDP.SelectedDate = DateTime.Now.AddDays(allInStock ? 3 : 6);
        }

        // подсчёт суммы и скидки в реальном времени
        private void UpdateTotals()
        {
            decimal sum = 0;
            decimal discount = 0;
            foreach (Product p in selectedProducts)
            {
                sum += p.ProductCost * p.Quantity;
                discount += p.ProductCost * p.ProductDiscountAmount / 100m * p.Quantity;
            }
            SumTB.Text = (sum - discount).ToString("0.00") + " рублей"; // с учётом скидки
            DiscountTB.Text = discount.ToString("0.00") + " рублей";
        }

        private void BtnPlus_Click(object sender, RoutedEventArgs e)
        {
            Product prod = (sender as Button).DataContext as Product; // товар этой строки
            if (prod == null)
                return;

            // находим позицию заказа и увеличиваем количество
            OrderProduct selectedOP = selectedOrderProducts.FirstOrDefault(p => p.ProductArticleNumber == prod.ProductArticleNumber);
            if (selectedOP == null)
                return;

            prod.Quantity++;
            selectedOP.Quantity = prod.Quantity;

            SetDeliveryDate();
            UpdateTotals();
            ShoeListView.Items.Refresh();
        }

        private void BtnMinus_Click(object sender, RoutedEventArgs e)
        {
            Product prod = (sender as Button).DataContext as Product;
            if (prod == null)
                return;

            OrderProduct selectedOP = selectedOrderProducts.FirstOrDefault(p => p.ProductArticleNumber == prod.ProductArticleNumber);
            if (selectedOP == null)
                return;

            prod.Quantity--;
            selectedOP.Quantity = prod.Quantity;

            if (prod.Quantity <= 0) // количество 0, удаляем товар из заказа
            {
                prod.Quantity = 0;
                selectedOrderProducts.Remove(selectedOP);
                selectedProducts.Remove(prod);
                ShoeListView.ItemsSource = null;
                ShoeListView.ItemsSource = selectedProducts;
            }

            if (selectedOrderProducts.Count == 0) // заказ пуст, закрываем окно
            {
                MessageBox.Show("Заказ пуст");
                Close();
                return;
            }

            SetDeliveryDate();
            UpdateTotals();
            ShoeListView.Items.Refresh();
        }

        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            if (PickupCombo.SelectedItem == null)
            {
                MessageBox.Show("Выберите пункт выдачи");
                return;
            }
            if (DeliveryDP.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату доставки");
                return;
            }

            var context = Губайдуллин41Entities.GetContext();

            // проверяем актуальное количество товара на складе перед сохранением
            foreach (Product p in selectedProducts)
            {
                Product databaseProduct = context.Product.FirstOrDefault(q => q.ProductArticleNumber == p.ProductArticleNumber);
                if (databaseProduct == null)
                {
                    MessageBox.Show("Товар " + p.ProductName + " не найден в базе данных");
                    return;
                }
                p.ProductQuantityInStock = databaseProduct.ProductQuantityInStock;
            }

            SetDeliveryDate();

            Order order = new Order(); // новый заказ
            order.OrderDate = DateTime.Now.Date;
            order.OrderDeliveryDate = DeliveryDP.SelectedDate.Value;
            order.OrderPickupPointID = (PickupCombo.SelectedItem as PickupPoint).PickupPointID;
            order.OrderClientID = currentUser == null ? (int?)null : currentUser.UserID; // клиент или гость
            order.OrderCode = new Random().Next(100, 1000); // код получения из 3 цифр
            order.OrderStatus = "Новый";

            foreach (OrderProduct op in selectedOrderProducts)
            {
                OrderProduct newOP = new OrderProduct();
                newOP.ProductArticleNumber = op.ProductArticleNumber;
                newOP.Quantity = op.Quantity;
                order.OrderProduct.Add(newOP); // позиции заказа
            }

            context.Order.Add(order);
            try
            {
                context.SaveChanges(); // записываем в БД
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
                return;
            }

            MessageBox.Show("Заказ № " + order.OrderID + " сохранён. Код получения: " + order.OrderCode);
            foreach (Product p in selectedProducts)
                p.Quantity = 0;
            selectedOrderProducts.Clear(); // заказ очищен
            Close();
        }
    }
}
