// System — базовые типы и исключения
using System;
// Обобщённые коллекции (List)
using System.Collections.Generic;
// Работа с файлами и путями
using System.IO;
// LINQ-запросы
using System.Linq;
// Сериализация JSON
using Newtonsoft.Json;

// Пространство имён проекта
namespace RepairShopWpf
{
    // Хранилище заявок: список в памяти + JSON-файл на диске
    public class RepairRepository
    {
        // Полный путь к файлу данных (рядом с exe)
        private readonly string _filePath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "repairs.json");

        // Настройки сериализации (создаются один раз)
        private readonly JsonSerializerSettings _jsonSettings = new JsonSerializerSettings
        {
            // Человекочитаемый JSON с отступами
            Formatting = Formatting.Indented,
            // Даты в международном формате ISO
            DateFormatString = "yyyy-MM-ddTHH:mm:ss"
        };

        // Список всех заявок (аналог таблицы базы данных)
        private readonly List<RepairItem> _items = new List<RepairItem>();

        // Счётчик уникальных номеров заявок
        private int _nextId = 1;

        // Конструктор — при создании объекта сразу загружаем данные
        public RepairRepository()
        {
            // Загружаем заявки из файла
            Load();
        }

        // Загрузка из JSON (readonly-безопасно: Clear + AddRange)
        private void Load()
        {
            // Если файла нет (первый запуск) — выходим, список пуст
            if (!File.Exists(_filePath)) return;
            try
            {
                // Читаем весь текст файла и десериализуем во временный список
                var loaded = JsonConvert.DeserializeObject<List<RepairItem>>(File.ReadAllText(_filePath))
                             ?? new List<RepairItem>();
                // Очищаем текущий список (присваивать readonly нельзя)
                _items.Clear();
                // Добавляем загруженные заявки
                _items.AddRange(loaded);
                // Следующий номер = максимальный существующий Id + 1
                _nextId = _items.Count > 0 ? _items.Max(x => x.Id) + 1 : 1;
            }
            catch (Exception ex)
            {
                // Файл повреждён — сообщаем и начинаем с пустой базы
                System.Windows.MessageBox.Show("Ошибка загрузки файла: " + ex.Message);
                _items.Clear();
                _nextId = 1;
            }
        }

        // Сохранение в JSON + резервная копия .bak
        private void Save()
        {
            try
            {
                // Если файл существует — сохраняем его копию как .bak
                if (File.Exists(_filePath))
                    File.Copy(_filePath, _filePath + ".bak", true);
                // Сериализуем список и записываем в файл
                File.WriteAllText(_filePath, JsonConvert.SerializeObject(_items, _jsonSettings));
            }
            catch (Exception ex)
            {
                // Ошибка записи — сообщаем
                System.Windows.MessageBox.Show("Ошибка сохранения файла: " + ex.Message);
            }
        }

        // Добавление новой заявки с автонумерацией
        public void Add(RepairItem item)
        {
            // Присваиваем номер и увеличиваем счётчик
            item.Id = _nextId++;
            // Добавляем в список
            _items.Add(item);
            // Сразу пишем на диск
            Save();
        }

        // Все заявки (копия списка)
        public List<RepairItem> GetAll() => _items.ToList();

        // Заявка по номеру (null, если нет)
        public RepairItem GetById(int id) => _items.FirstOrDefault(x => x.Id == id);

        // Универсальный поиск по всем полям (IndexOf — совместимость с .NET Framework)
        public List<RepairItem> Search(string term)
        {
            return _items.Where(x =>
                // ФИО клиента содержит слово
                x.ClientName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                // Модель содержит слово
                x.Model.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                // Серийный номер содержит слово
                x.SerialNumber.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                // Тип техники содержит слово
                x.DeviceType.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                // Мастер содержит слово (null-защита для старых записей)
                (x.Master ?? "").IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
            ).ToList();
        }

        // Принудительная запись изменений на диск
        public void Flush() => Save();

        // Удаление заявки по номеру
        public bool Delete(int id)
        {
            // Находим заявку
            var item = GetById(id);
            // Нет — false
            if (item == null) return false;
            // Удаляем из списка
            bool removed = _items.Remove(item);
            // Пишем изменения на диск
            if (removed) Save();
            return removed;
        }

        // Полная очистка базы
        public void ClearAll()
        {
            // Очищаем список
            _items.Clear();
            // Сбрасываем счётчик номеров
            _nextId = 1;
            // Сохраняем пустой список
            Save();
        }
    }
}