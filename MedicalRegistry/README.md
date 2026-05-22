# 🏥 Реєстр медичних записів
### Криптографічний контроль доступу та логування

---

## Вимоги

| Компонент | Версія |
|-----------|--------|
| Visual Studio | 2022 (17.x+) |
| .NET SDK | 8.0 |
| Windows | 10/11 x64 |

---

## Встановлення та запуск

### 1. Відкрити проект
```
Файл → Відкрити → Рішення → MedicalRegistry.sln
```

### 2. Встановити NuGet-пакети
```
Інструменти → Диспетчер пакетів NuGet → Відновити пакети рішення
```
**АБО** у Package Manager Console:
```powershell
Update-Package -reinstall
```

### 3. Виконати міграцію БД
У **Package Manager Console** (Tools → NuGet Package Manager → Package Manager Console):
```powershell
Add-Migration InitialCreate
Update-Database
```

### 4. Запустити
`F5` — з відладкою  
`Ctrl+F5` — без відладки

---

## Тестові облікові записи

| Логін | Пароль | Роль | Права |
|-------|--------|------|-------|
| `admin` | `Admin@123` | Адміністратор | Повний доступ |
| `doctor1` | `Doctor@123` | Лікар | Медзаписи пацієнтів |
| `doctor2` | `Doctor@123` | Лікар | Медзаписи пацієнтів |
| `patient1` | `Patient@123` | Пацієнт | Тільки свої записи |
| `patient2` | `Patient@123` | Пацієнт | Тільки свої записи |

---

## Архітектура безпеки

### Шифрування даних
- **AES-256-CBC** — шифрування всіх медичних полів у БД
- Унікальний **IV (вектор ініціалізації)** для кожного запису
- Ключ виводиться через **PBKDF2-SHA256** (100 000 ітерацій)

### Цілісність записів
- **HMAC-SHA256** підпис кожного медичного запису
- Перевірка при кожному читанні
- Константно-часове порівняння (захист від timing attacks)

### Паролі
- **bcrypt** з cost-фактором 12
- Вбудована сіль запобігає rainbow table атакам

### Контроль доступу
- **RBAC** з трьома ролями: Admin, Doctor, Patient
- Перевірка на рівні сервісу при кожній операції
- Блокування після 5 невдалих спроб входу (15 хвилин)

### Аудит-лог
- Фіксація **всіх** дій: вхід, перегляд, зміна, видалення
- Незмінний (soft-delete для записів, але лог не видаляється)
- Пошук і фільтрація в адмін-панелі

---

## Структура проекту

```
MedicalRegistry/
├── Models/
│   ├── User.cs              # Модель користувача
│   ├── MedicalRecord.cs     # Медичний запис (зашифрований)
│   ├── AuditLog.cs          # Запис аудиту
│   └── UserSession.cs       # Активна сесія
├── Services/
│   ├── AppConfig.cs         # Конфігурація (ключі)
│   ├── CryptoService.cs     # AES-256 + HMAC + bcrypt
│   ├── AuthService.cs       # Аутентифікація + lockout
│   ├── AuditService.cs      # Журнал аудиту
│   ├── UserService.cs       # Управління користувачами
│   └── MedicalRecordService.cs  # CRUD медзаписів
├── Data/
│   ├── AppDbContext.cs      # EF Core контекст
│   └── DatabaseInitializer.cs  # Seed-дані
└── Forms/
    ├── LoginForm.cs         # Форма входу
    ├── MainForm.cs          # Головне вікно
    ├── PatientsControl.cs   # Список пацієнтів
    ├── RecordsControl.cs    # Медичні записи
    ├── RecordDetailForm.cs  # Деталі запису
    ├── AddRecordForm.cs     # Додавання запису
    ├── AuditLogControl.cs   # Журнал аудиту
    ├── UsersControl.cs      # Управління юзерами
    └── UserForms.cs         # Форми створення/редагування юзерів
```

---

## База даних

SQLite файл зберігається в:
```
%AppData%\MedicalRegistry\medical_registry.db
```

Переглянути вміст можна через [DB Browser for SQLite](https://sqlitebrowser.org/).
Зверніть увагу: медичні поля у таблиці `MedicalRecords` будуть видні як **Base64-зашифрований текст**.
