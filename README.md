# LLC — Linux-Like Clipboard for Windows

Лёгкая нативная утилита для Windows, переносящая привычную логику работы с буфером обмена из Linux и добавляющая быстрые действия по клику колёсиком мыши.

## Возможности
- **Автокопирование при выделении:** выделите текст мышью — он автоматически скопируется в буфер обмена.
- **Вставка по клику колёсиком (СКМ):** нажмите на колёсико мыши в любом текстовом поле для быстрой вставки.
- **Спецдействия (Клавиша + СКМ):**
  - N + СКМ — создать новую папку в активном окне Проводника (или на Рабочем столе) с именем из буфера.
  - T + СКМ — создать текстовый файл (.txt) в текущей папке с содержимым из буфера.
  - F + СКМ — вставить текст без форматирования (Plain Text).
- **Чёрный список программ:** автоматическое отключение в играх, 3D-редакторах и других указанных процессах.
- **Настройка через трей:** смена горячих клавиш, чувствительности выделения и автозапуск с Windows.

## Сборка из исходников
Требуется [.NET 10 SDK](https://microsoft.com) и [Inno Setup 6](https://jrsoftware.org) (для сборки установщика):

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

---
*Linux is a registered trademark of Linus Torvalds. This project is an independent utility for Windows and is not affiliated with Linux Foundation.*
