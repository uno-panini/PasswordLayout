<h1 align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/name-dark.svg">
    <img alt="PasswordLayout" src="docs/name-light.svg" width="370">
  </picture>
</h1>

<p align="center">
  В поле пароля — английская раскладка.<br>При выходе из поля — прежняя.
</p>

<p align="center">
  <a href="https://github.com/uno-panini/PasswordLayout/releases/latest/download/PasswordLayout.exe"><img src="docs/download-ru.svg" alt="Скачать EXE для Windows x64" height="32"></a>
  <a href="https://github.com/uno-panini/PasswordLayout/releases/tag/v1.0.0"><img src="docs/version.svg" alt="v1.0.0" height="32"></a>
  <a href="LICENSE"><img src="docs/license.svg" alt="MIT" height="32"></a>
  <a href="README.en.md"><img src="docs/en.svg" alt="English" height="32"></a>
</p>

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/focus-dark.svg">
    <img src="docs/focus-light.svg" width="760" alt="В обычном поле активна русская раскладка, в поле пароля — английская.">
  </picture>
</p>

## Быстрый старт

1. Скачайте [**PasswordLayout.exe**](https://github.com/uno-panini/PasswordLayout/releases/latest/download/PasswordLayout.exe) (19 КБ) и положите в удобную папку, например `%LOCALAPPDATA%\Programs\PasswordLayout`.
2. Запустите EXE. Рядом с часами появится значок **EN**. Windows может поместить его в скрытые значки.
3. Для автозапуска щёлкните по **EN** правой кнопкой и выберите **«Запускать при входе в Windows»**.

Нужны Windows x64, .NET Framework 4.8 и установленная английская раскладка. Права администратора и расширения для браузера не требуются.

<details>
<summary>Как проверить скачанный файл</summary>

У EXE нет цифровой подписи. В папке с файлом проверьте его контрольную сумму в PowerShell.

```powershell
Get-FileHash .\PasswordLayout.exe -Algorithm SHA256
```

Сравните полученное значение с [SHA256SUMS.txt](https://github.com/uno-panini/PasswordLayout/releases/latest/download/SHA256SUMS.txt) из того же релиза. Если предпочитаете собрать программу самостоятельно, перейдите к [сборке из исходников](#сборка-из-исходников).

</details>

## Когда меняется раскладка

| Действие | Что произойдёт |
| --- | --- |
| Щёлкнуть в поле пароля или перейти к нему клавишей <kbd>Tab</kbd> | Включится английская раскладка |
| Перейти из пароля в поле подтверждения | Английская раскладка останется активной |
| Вернуться в обычное поле или другое окно | Вернётся предыдущая раскладка |
| Вручную выбрать другой язык в поле пароля | Программа сохранит ваш выбор |

Если включена английская раскладка, программа её не меняет. В остальных случаях она выбирает английскую США, а при её отсутствии — другую установленную английскую раскладку.

## Что видит программа

При смене фокуса [Switcher.cs](src/Switcher.cs) запрашивает у Windows UI Automation свойство [`IsPassword`](https://learn.microsoft.com/en-us/windows/win32/winauto/uiauto-supporteditcontroltype). Затем [Keyboard.cs](src/Keyboard.cs) отправляет активному окну [запрос на смену раскладки](https://learn.microsoft.com/en-us/windows/win32/winmsg/wm-inputlangchangerequest) и проверяет результат.

Утилита не читает содержимое полей, не перехватывает нажатия клавиш, не использует буфер обмена, не пишет журнал и не обращается к сети.

**Ограничения.** Переключение работает в обычном сеансе Windows. Экран входа и защищённый рабочий стол UAC недоступны. Приложение может отклонить смену языка или не сообщить Windows о нестандартном поле пароля.

## Управление

Двойной щелчок по **EN** ставит переключение на паузу и возобновляет его. Для удаления снимите флажок автозапуска в меню значка, выберите **«Выйти»** и удалите EXE.

<details>
<summary>Командная строка и автозапуск</summary>

| Команда | Действие |
| --- | --- |
| `PasswordLayout.exe --enable-startup` | Добавить текущий EXE в автозагрузку |
| `PasswordLayout.exe --disable-startup` | Убрать эту копию из автозагрузки |
| `PasswordLayout.exe --stop` | Завершить программу в текущем сеансе |

Автозапуск по умолчанию выключен. Для него используется значение `PasswordLayout` в `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. Перед переносом EXE в другую папку отключите автозапуск, а затем включите его из новой папки.

</details>

## Сборка из исходников

Запустите сценарий в PowerShell из корневой папки репозитория.

```powershell
.\build.ps1
```

Готовый файл — `build\PasswordLayout.exe`. Сценарий использует компилятор C# из .NET Framework и системную библиотеку UI Automation. Пакеты из интернета не загружаются.

<details>
<summary>Проверка в браузере без ввода пароля</summary>

Откройте локальный файл [tests/check.html](tests/check.html) в браузере. В первом поле выберите русскую раскладку и нажмите **«Проверить переходы»**. Страница перемещает фокус между пустыми полями. Ожидаемая последовательность — `RU → EN → EN → RU → EN → RU → RU → EN → RU`.

Для независимой проверки запустите отдельный измеритель и в течение 15 секунд повторите тест в браузере.

```powershell
.\build.ps1 -WithProbe
.\build\CheckLayout.exe 15000
```

Измеритель показывает только изменения раскладки активного окна. Его код не входит в основную программу.

</details>

Проверено в Windows 11 25H2 на Microsoft Edge 159 и Google Chrome 159, включая переходы между браузерами.
