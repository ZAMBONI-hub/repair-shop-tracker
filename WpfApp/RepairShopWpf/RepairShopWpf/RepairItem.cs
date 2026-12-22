// Подключаем System — базовые типы (DateTime)
using System;
// Подключаем Newtonsoft.Json — сериализация в JSON
using Newtonsoft.Json;
// Подключаем конвертеры (enum сохраняется строкой)
using Newtonsoft.Json.Converters;

// Пространство имён проекта
namespace RepairShopWpf
{
    // Перечисление статусов ремонта
    public enum RepairStatus
    {
        // Техника только принята в сервис
        Принята = 1,
        // Мастер приступил к ремонту
        ВРемонт = 2,
        // Ремонт завершён
        Готова = 3,
        // Клиент забрал технику
        Выдана = 4,
        // Клиент отказался от ремонта
        Отказ = 5
    }

    // Класс одной заявки на ремонт
    public class RepairItem
    {
        // Уникальный номер заявки
        public int Id { get; set; }
        // Тип техники (ноутбук, телефон...)
        public string DeviceType { get; set; }
        // Модель
        public string Model { get; set; }
        // Серийный номер
        public string SerialNumber { get; set; }
        // Описание неисправности
        public string Problem { get; set; }
        // ФИО клиента
        public string ClientName { get; set; }
        // Телефон клиента
        public string ClientPhone { get; set; }
        // Мастер-исполнитель
        public string Master { get; set; }
        // Дата приёма техники
        public DateTime AcceptDate { get; set; }
        // Статус (в JSON сохраняется текстом)
        [JsonConverter(typeof(StringEnumConverter))]
        public RepairStatus Status { get; set; }
        // Предварительная стоимость ремонта
        public decimal Price { get; set; }
        // Комментарий мастера
        public string Comment { get; set; }
    }
}