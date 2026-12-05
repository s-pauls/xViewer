# 🚀 Инструкция по сборке Image Presenter

## ⚠️ Системные требования

- **Windows 10 / Windows 11**
- **.NET 6.0 SDK** или выше (скачать с https://dotnet.microsoft.com/download)
- **Visual Studio 2022** (рекомендуется) ИЛИ **Visual Studio Code** + .NET CLI

## 🛠️ Способ 1: Через Visual Studio 2022 (самый простой)

1. **Скачайте и установите Visual Studio 2022** (с поддержкой .NET и WPF)
   - https://visualstudio.microsoft.com/vs/

2. **Откройте проект:**
   - Файл → Open → Folder (выберите папку с файлами)
   - ИЛИ двойной клик на `ImagePresenter.csproj`

3. **Соберите проект:**
   - Build → Build Solution (Ctrl+Shift+B)
   - Ждите завершения сборки (~30-60 сек)

4. **Готовый .exe файл будет здесь:**
   ```
   ImagePresenter\bin\Release\net6.0-windows\ImagePresenter.exe
   ```

5. **Скопируйте ImagePresenter.exe на рабочий стол** — готово! ✅

---

## 🛠️ Способ 2: Через командную строку (.NET CLI)

### На Windows:

1. **Установите .NET 6 SDK:**
   - https://dotnet.microsoft.com/download
   - Выберите "Download .NET 6.0 SDK"

2. **Откройте командную строку** (Win+R → `cmd` → Enter)

3. **Перейдите в папку проекта:**
   ```bash
   cd C:\Users\YourName\Desktop\ImagePresenter
   ```

4. **Соберите в режиме Release:**
   ```bash
   dotnet publish -c Release -o ./publish
   ```
   Ждите завершения (~30-60 сек)

5. **Найдите готовый файл:**
   ```
   publish\ImagePresenter.exe
   ```

6. **Скопируйте на рабочий стол:**
   ```bash
   copy publish\ImagePresenter.exe "%USERPROFILE%\Desktop\"
   ```

7. **Готово! Двойной клик на рабочем столе для запуска** ✅

---

## 📋 Полная структура проекта

```
ImagePresenter/
├── App.xaml                  # Инициализация приложения
├── App.xaml.cs              # Code-behind приложения
├── AppConfig.cs             # Управление конфигурацией
├── ImageNavigator.cs        # Логика навигации по картинкам
├── ImagePresenter.csproj    # Файл проекта
├── MainWindow.xaml          # Интерфейс (XAML)
├── MainWindow.xaml.cs       # Логика окна (код)
├── NaturalSort.cs           # Натуральная сортировка файлов
├── Program.cs               # Точка входа
├── README.md                # Основная документация
├── FEATURES.md              # Описание возможностей
├── ZOOM.md                  # Документация масштабирования
└── BUILD_INSTRUCTIONS.md    # Эта файл
```

---

## ✅ Проверка сборки

Если всё собралось успешно, вы должны увидеть:
```
Build succeeded in 45 seconds
```

Если ошибка — проверьте:
1. ✅ Установлен ли .NET 6 SDK?
   ```bash
   dotnet --version
   ```
   Должно вывести версию (6.0.xxx или выше)

2. ✅ Все ли файлы на месте?
   - App.xaml, App.xaml.cs, ImagePresenter.csproj, и т.д.

3. ✅ Правильный рабочий путь?
   ```bash
   dir *.csproj
   ```
   Должен вывести `ImagePresenter.csproj`

---

## 🚀 Запуск приложения

### Из папки сборки:
```bash
cd publish
ImagePresenter.exe
```

### Или двойной клик на:
```
publish\ImagePresenter.exe
```

### Или скопировать на рабочий стол и запустить оттуда

---

## 📦 Распространение .exe

**Готовый .exe можно:**
- ✅ Скопировать на рабочий стол
- ✅ Отправить по email
- ✅ Положить на флешку
- ✅ Переместить на другой ПК (если установлен .NET 6 Runtime)

**Зависимости:**
- Нужен установленный **.NET 6 Runtime** на целевом ПК
- На большинстве современных Windows он уже установлен
- Если нет — скачать отсюда: https://dotnet.microsoft.com/download

---

## 🔧 Сборка в one-file (опционально)

Если хочется выпустить приложение как **один .exe без зависимостей**:

1. **Отредактируйте ImagePresenter.csproj:**
   ```xml
   <PropertyGroup>
     <PublishSingleFile>true</PublishSingleFile>
     <SelfContained>true</SelfContained>
     <RuntimeIdentifier>win-x64</RuntimeIdentifier>
   </PropertyGroup>
   ```

2. **Соберите:**
   ```bash
   dotnet publish -c Release -r win-x64 --self-contained
   ```

3. **Готовый файл будет в:**
   ```
   publish\ImagePresenter.exe
   ```
   (~150 MB вместо 50 MB)

---

## 📝 Рекомендации

| Параметр | Рекомендация |
|----------|-------------|
| Способ сборки | Visual Studio 2022 (проще) |
| Типичное время | 30-60 секунд |
| Размер .exe | ~50 MB (с Runtime), ~150 MB (self-contained) |
| Системные требования | Windows 10/11, .NET 6+ |

---

## 💡 Что делать если что-то не получается?

### .NET SDK не установлен
```
Решение: Скачать с https://dotnet.microsoft.com/download
Выбрать "Download .NET 6.0 SDK" → выбрать Windows → запустить установку
```

### Ошибка "CS1705: Assembly references a higher version"
```
Решение: Обновить .NET SDK командой: dotnet --version
Если ниже 6.0 — обновить вручную
```

### Ошибка при компиляции XAML
```
Решение: Убедиться, что все файлы *.xaml на месте
Проверить, что нет опечаток в именах файлов
```

### Приложение не запускается
```
Решение: Проверить установлен ли .NET Runtime
Запустить в cmd: dotnet --info
```

---

## 📞 Быстрая справка команд

```bash
# Проверить версию .NET
dotnet --version

# Собрать Release версию
dotnet build -c Release

# Собрать и опубликовать
dotnet publish -c Release -o ./publish

# Собрать self-contained версию
dotnet publish -c Release -r win-x64 --self-contained

# Очистить лишние файлы
dotnet clean
```

---

## ✨ Готово!

После сборки у вас появится файл:
```
ImagePresenter.exe
```

Скопируйте его на рабочий стол и пользуйтесь! 🚀

**Версия:** 1.2.0  
**Статус:** Готово к использованию ✅
