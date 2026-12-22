// System — базовые типы
using System;
// LINQ-запросы
using System.Linq;
// Классы WPF-окон
using System.Windows;
// Ввод с клавиатуры/мыши
using System.Windows.Input;

// Пространство имён проекта
namespace RepairShopWpf
{
    // Логика главного окна
    public partial class MainWindow : Window
    {
        // Единое хранилище заявок для всего окна
        private readonly RepairRepository repo = new RepairRepository();

        // Конструктор окна
        public MainWindow()
        {
            // Обязательный вызов — создаёт элементы из XAML
            InitializeComponent();
            // Показываем все заявки в таблице
            RefreshGrid();
        }

        // Обновляет таблицу (и статистику)
        private void RefreshGrid(System.Collections.Generic.List<RepairItem> source = null)
        {
            // Если источник не передан — берём все заявки
            ItemsGrid.ItemsSource = source ?? repo.GetAll();
            // Пересчитываем статистику
            UpdateStats();
        }

        // Считает и выводит статистику (общую + по мастерам)
        private void UpdateStats()
        {
            // Все заявки
            var items = repo.GetAll();

            // Обновляем бейдж с количеством заявок
            CountBadge.Text = items.Count.ToString();

            // Нет данных — сообщение
            if (items.Count == 0)
            {
                StatsText.Text = "Заявок нет.";
                return;
            }

            // Общая статистика
            string s = $"Всего заявок: {items.Count} | " +
                       $"Сумма: {items.Sum(i => i.Price)} | " +
                       $"Средняя: {items.Average(i => i.Price):F2}";

            // Разбивка по статусам
            foreach (var g in items.GroupBy(i => i.Status))
                s += $" | {g.Key}: {g.Count()}";

            // Статистика по мастерам
            s += "\nМастера:";
            foreach (var m in items.GroupBy(i => string.IsNullOrEmpty(i.Master) ? "(без)" : i.Master)
                                   .OrderByDescending(g => g.Count()))
                s += $"  {m.Key}: {m.Count()} шт., сумма {m.Sum(x => x.Price)}";

            // Выводим строку статистики
            StatsText.Text = s;
        }

        // ==== ОБРАБОТЧИКИ КНОПОК ====

        // Кнопка «Найти»
        private void Search_Click(object sender, RoutedEventArgs e)
        {
            // Слово из поля поиска
            string term = SearchBox.Text?.Trim();
            // Пустое слово — показываем всё
            if (string.IsNullOrEmpty(term)) { RefreshGrid(); return; }
            // Показываем найденное
            RefreshGrid(repo.Search(term));
        }

        // Кнопка «Сброс»
        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            // Очищаем поле поиска
            SearchBox.Text = "";
            // Показываем все заявки
            RefreshGrid();
        }

        // Enter в поле поиска — запуск поиска
        private void SearchBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) Search_Click(null, null);
        }

        // Двойной клик по строке — редактирование
        private void ItemsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            // Вызываем тот же обработчик, что и кнопка «Редактировать»
            Edit_Click(null, null);
        }

        // Кнопка «Добавить» — окно новой заявки
        private void Add_Click(object sender, RoutedEventArgs e)
        {
            // Создаём пустую заявку с начальными значениями
            var win = new EditWindow(new RepairItem
            {
                // Дата приёма — текущий момент
                AcceptDate = DateTime.Now,
                // Начальный статус
                Status = RepairStatus.Принята
            }, repo, isNew: true);
            // Показываем окно и ждём закрытия
            win.ShowDialog();
            // Обновляем таблицу
            RefreshGrid();
        }

        // Кнопка «Редактировать» — окно выбранной заявки
        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            // Заявка, выделенная в таблице
            var item = ItemsGrid.SelectedItem as RepairItem;
            // Проверка выделения
            if (item == null)
            {
                MessageBox.Show("Выберите заявку в таблице!");
                return;
            }
            // Открываем окно редактирования
            var win = new EditWindow(item, repo, isNew: false);
            win.ShowDialog();
            // Обновляем таблицу
            RefreshGrid();
        }

        // Кнопка «Статус» — быстрая смена статуса
        private void Status_Click(object sender, RoutedEventArgs e)
        {
            // Выделенная заявка
            var item = ItemsGrid.SelectedItem as RepairItem;
            // Проверка выделения
            if (item == null)
            {
                MessageBox.Show("Выберите заявку в таблице!");
                return;
            }

            // Показываем диалог ввода номера статуса (Microsoft.VisualBasic)
            var result = Microsoft.VisualBasic.Interaction.InputBox(
                "Введите новый статус:\n1 - Принята\n2 - ВРемонт\n3 - Готова\n4 - Выдана\n5 - Отказ",
                "Смена статуса заявки №" + item.Id, ((int)item.Status).ToString());

            // Отмена или пустой ввод — ничего не делаем
            if (string.IsNullOrWhiteSpace(result)) return;
            // Проверяем номер статуса
            if (!int.TryParse(result, out int st) || st < 1 || st > 5)
            {
                MessageBox.Show("Нужно число от 1 до 5!");
                return;
            }
            // Меняем статус
            item.Status = (RepairStatus)st;
            // Сохраняем в файл
            repo.Flush();
            // Обновляем таблицу
            RefreshGrid();
        }

        // Кнопка «Удалить» — удаление выбранной заявки
        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            // Выделенная заявка
            var item = ItemsGrid.SelectedItem as RepairItem;
            // Проверка выделения
            if (item == null)
            {
                MessageBox.Show("Выберите заявку в таблице!");
                return;
            }
            // Предупреждение для активных заявок
            string warn = "";
            if (item.Status != RepairStatus.Выдана && item.Status != RepairStatus.Отказ)
                warn = "\n\n⚠ Техника ещё в сервисе!";

            // Диалог подтверждения
            if (MessageBox.Show(
                $"Удалить заявку №{item.Id} ({item.Model}, {item.ClientName})?{warn}",
                "Удаление", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                // Удаляем из памяти и файла
                repo.Delete(item.Id);
                // Обновляем таблицу
                RefreshGrid();
            }
        }

        // Кнопка «Все» — удаление всех заявок (двойное подтверждение)
        private void DeleteAll_Click(object sender, RoutedEventArgs e)
        {
            // Первое подтверждение
            if (MessageBox.Show("Удалить ВСЕ заявки? Действие необратимо!",
                "Удаление всех", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
            // Второе подтверждение
            if (MessageBox.Show("Вы ТОЧНО уверены? Это последнее предупреждение!",
                "Последнее подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
            // Очищаем базу
            repo.ClearAll();
            // Обновляем таблицу
            RefreshGrid();
        }
    }
}