// System — базовые типы
using System;
// Классы WPF-окон
using System.Windows;

// Пространство имён проекта
namespace RepairShopWpf
{
    // Окно добавления/редактирования заявки
    public partial class EditWindow : Window
    {
        // Редактируемая заявка
        private readonly RepairItem _item;
        // Хранилище заявок
        private readonly RepairRepository _repo;
        // Режим: true — новая заявка, false — редактирование
        private readonly bool _isNew;

        // Конструктор: принимает заявку, хранилище и признак новой записи
        public EditWindow(RepairItem item, RepairRepository repo, bool isNew)
        {
            // Создание элементов из XAML
            InitializeComponent();
            // Сохраняем параметры в поля
            _item = item;
            _repo = repo;
            _isNew = isNew;

            // Заголовок в зависимости от режима
            TitleText.Text = isNew ? "Новая заявка" : $"Заявка №{item.Id}";

            // Заполняем поля текущими значениями (null-защита)
            TypeBox.Text = item.DeviceType ?? "";
            ModelBox.Text = item.Model ?? "";
            SerialBox.Text = item.SerialNumber ?? "";
            ProblemBox.Text = item.Problem ?? "";
            ClientBox.Text = item.ClientName ?? "";
            PhoneBox.Text = item.ClientPhone ?? "";
            MasterBox.Text = item.Master ?? "";
            PriceBox.Text = item.Price.ToString();
            CommentBox.Text = item.Comment ?? "";

            // Заполняем список всеми статусами
            foreach (RepairStatus s in Enum.GetValues(typeof(RepairStatus)))
                StatusBox.Items.Add(s);
            // Выделяем текущий статус
            StatusBox.SelectedItem = item.Status;
        }

        // Кнопка «Сохранить»
        private void Save_Click(object sender, RoutedEventArgs e)
        {
            // Проверка обязательных полей
            if (string.IsNullOrWhiteSpace(ModelBox.Text) ||
                string.IsNullOrWhiteSpace(ClientBox.Text))
            {
                MessageBox.Show("Заполните модель и ФИО клиента!");
                return;
            }

            // Проверка корректности цены
            if (!decimal.TryParse(PriceBox.Text, out decimal price) || price < 0)
            {
                MessageBox.Show("Стоимость — неотрицательное число!");
                return;
            }

            // Переносим значения из полей в объект заявки
            _item.DeviceType = TypeBox.Text.Trim();
            _item.Model = ModelBox.Text.Trim();
            _item.SerialNumber = SerialBox.Text.Trim();
            _item.Problem = ProblemBox.Text.Trim();
            _item.ClientName = ClientBox.Text.Trim();
            _item.ClientPhone = PhoneBox.Text.Trim();
            _item.Master = MasterBox.Text.Trim();
            _item.Status = (RepairStatus)StatusBox.SelectedItem;
            _item.Price = price;
            _item.Comment = CommentBox.Text.Trim();

            // Новая заявка — добавляем; иначе — сохраняем изменения
            if (_isNew) _repo.Add(_item);
            else _repo.Flush();

            // Закрываем окно с результатом «успех»
            DialogResult = true;
        }
    }
}