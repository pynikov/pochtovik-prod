# Сборка команды и проверки

[Индекс](INDEX.md) · [Зависимости](DEPENDENCIES.md)

## Сборка для Windows x64

Нужен .NET 10 SDK и доступ к NuGet. Прямые версии закреплены в [MailArchive.csproj](../src/MailArchive.csproj); текущий пакетный состав описан в [DEPENDENCIES.json](DEPENDENCIES.json).

```powershell
& '.\src\Собрать.ps1'
```

Сценарий публикует Release `win-x64`, self-contained, единый EXE с извлечением нативных библиотек, затем копирует EXE в корень checkout под именем `Почтовый архив.exe`. Он не заменяет EXE в другой рабочей папке автоматически. `src/bin/publish`, `bin`, `obj`, EXE и базы исключены из Git.

Для отдельного каталога результата:

```powershell
dotnet publish src/MailArchive.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None --source https://api.nuget.org/v3/index.json -o artifacts/release
```

Не собирайте поверх работающего EXE и не используйте рабочий почтовый архив для тестов. Пакет программы и репозиторий документации различаются: README, схемы, CI, тестовые снимки и Python не нужны для запуска. История приложения и история оформления хранятся отдельно в [CHANGELOG](CHANGELOG.md).

## Командные параметры

Все пути отчётов ниже относятся к выделенному тестовому или диагностическому каталогу. Аргументы определены в [Program.cs](../src/Program.cs). Параметры диагностики могут содержать адреса и сведения о письмах; результаты не публикуют в Git.

<table width="100%"><thead><tr><th width="250" align="left">Параметр</th><th width="250" align="left">Вход / результат</th><th width="500" align="left">Инициатор</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>--archive &lt;path&gt;</code></td><td align="left" valign="top" width="25%">Другая папка архива; влияет на обычный запуск и диагно&shy;стику</td><td align="left" valign="top" width="50%">Поль&shy;зова&shy;тель / сопро&shy;вожде&shy;ние</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--preview-self-test &lt;dir&gt;</code></td><td align="left" valign="top" width="25%">Тесто&shy;вый архив, HTML/CID, внешний локаль&shy;ный HTTP-источ&shy;ник, счёт&shy;чики, список</td><td align="left" valign="top" width="50%">Разра&shy;ботчик</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--client-self-test &lt;dir&gt;</code></td><td align="left" valign="top" width="25%">Изоли&shy;рован&shy;ные кон&shy;такты, правила, SMTP fixture, HTML и защита паролей</td><td align="left" valign="top" width="50%">Разра&shy;ботчик</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--polish-self-test &lt;dir&gt;</code></td><td align="left" valign="top" width="25%">Снимки окон и про&shy;верки редакторов / заголовков</td><td align="left" valign="top" width="50%">Разра&shy;ботчик</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--html-self-test &lt;dir&gt;</code></td><td align="left" valign="top" width="25%">Отдель&shy;ный HTML-пред&shy;про&shy;смотр и диагно&shy;стика WebView2</td><td align="left" valign="top" width="50%">Разра&shy;ботчик</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--self-test &lt;dir&gt;</code></td><td align="left" valign="top" width="25%">Импорт, поиск и нагру&shy;зочный тест на 18 000 тесто&shy;вых писем</td><td align="left" valign="top" width="50%">Разра&shy;ботчик</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--fixtures &lt;dir&gt;</code></td><td align="left" valign="top" width="25%">Допол&shy;нитель&shy;ные тесто&shy;вые MSG при <code>--self-test</code></td><td align="left" valign="top" width="50%">Разра&shy;ботчик</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--protocol-self-test &lt;dir&gt;</code></td><td align="left" valign="top" width="25%">Локаль&shy;ные прото&shy;кольные про&shy;верки</td><td align="left" valign="top" width="50%">Разра&shy;ботчик</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--all-mailbox-self-test &lt;dir&gt;</code></td><td align="left" valign="top" width="25%">Про&shy;верки после&shy;дова&shy;тельной очистки всех ящиков на fixture</td><td align="left" valign="top" width="50%">Разра&shy;ботчик</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--cleanup-self-test &lt;dir&gt;</code></td><td align="left" valign="top" width="25%">Про&shy;верки сохран&shy;ности и очистки на тесто&shy;вом сервере</td><td align="left" valign="top" width="50%">Разра&shy;ботчик</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--password-self-test &lt;dir&gt;</code></td><td align="left" valign="top" width="25%">Про&shy;верки пере&shy;носимых и Windows-защищён&shy;ных секре&shy;тов</td><td align="left" valign="top" width="50%">Разра&shy;ботчик</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--render-ui &lt;dir&gt;</code></td><td align="left" valign="top" width="25%">Снимки разме&shy;ров окна, функ&shy;цио&shy;нальные UI, пере&shy;мещение, прочте&shy;ние; нужен тесто&shy;вый архив с ящиком</td><td align="left" valign="top" width="50%">Разра&shy;ботчик</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--migrate-passwords &lt;report&gt;</code></td><td align="left" valign="top" width="25%">Сводка читае&shy;мости форма&shy;тов; архив откры&shy;вается, мигра&shy;ция следует поли&shy;тике храни&shy;лища</td><td align="left" valign="top" width="50%">Сопро&shy;вожде&shy;ние</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--sync-account &lt;account-file&gt; &lt;report&gt;</code></td><td align="left" valign="top" width="25%">Настройки Account в JSON → добавление / обновление ящика и реаль&shy;ная синхро&shy;низация; меняет архив</td><td align="left" valign="top" width="50%">Сопро&shy;вожде&shy;ние</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--server-inventory &lt;accounts-file&gt; &lt;report&gt;</code></td><td align="left" valign="top" width="25%">Реаль&shy;ный опрос сервера по пере&shy;данным настрой&shy;кам</td><td align="left" valign="top" width="50%">Сопро&shy;вожде&shy;ние</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--inspect-archive &lt;report&gt;</code></td><td align="left" valign="top" width="25%">Диагно&shy;стика архива</td><td align="left" valign="top" width="50%">Сопро&shy;вожде&shy;ние</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--build-mailbox-files &lt;report&gt;</code></td><td align="left" valign="top" width="25%">Создание / обновление файлов ящиков</td><td align="left" valign="top" width="50%">Сопро&shy;вожде&shy;ние</td></tr>
</tbody></table>


Пример безопасного запуска теста:

```powershell
& '.\artifacts\release\MailArchive.exe' --preview-self-test '.\artifacts\tests\preview'
```

## Проверки документации

Python 3 используется только для подготовки документации, не для программы:

```powershell
python tools/docs_inventory.py
python tools/render_diagrams.py
python tools/docs_inventory.py
python tools/docs_inventory.py --check
python tests/documentation.py
```

`docs_inventory.py` учитывает Git-файлы и новые неигнорируемые файлы checkout. Он обновляет дерево, каталог файлов, машинный реестр и SHA-256 документации. Изменения данных пользователя в область подсчёта не входят. `render_diagrams.py` пересоздаёт обзорные схемы из этого реестра и фиксированного описания архитектуры.

Документационные проверки сверяют ссылки, якоря, таблицы, изображения, SVG, числа, схемы, зависимости, реестры и приватность состава. Они не подключаются к почтовым серверам и не подтверждают доставку писем, установку программы или исправность пользовательской базы. GitHub Actions запускает именно эти проверки при изменениях репозитория.

## Технологии и зависимости

<table width="100%"><thead><tr><th width="250" align="left">Технология / компонент</th><th width="250" align="left">Версия</th><th width="500" align="left">Применение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%">C# / .NET</td><td align="left" valign="top" width="25%">10.0.14 runtime</td><td align="left" valign="top" width="50%">WinForms; само&shy;стоя&shy;тельная Windows x64-публикация.</td></tr>
<tr><td align="left" valign="top" width="25%">SDK .NET</td><td align="right" valign="top" width="25%">10.0.404</td><td align="left" valign="top" width="50%">Сборка и публи&shy;кация, поль&shy;зова&shy;телю не нужен.</td></tr>
<tr><td align="left" valign="top" width="25%">Microsoft.Web.WebView2</td><td align="right" valign="top" width="25%">1.0.4314.35</td><td align="left" valign="top" width="50%">HTML-пред&shy;про&shy;смотр; нужен отдель&shy;ный WebView2 Runtime.</td></tr>
<tr><td align="left" valign="top" width="25%">MailKit / MimeKit</td><td align="right" valign="top" width="25%">4.18.2</td><td align="left" valign="top" width="50%">IMAP, POP3, SMTP и MIME.</td></tr>
<tr><td align="left" valign="top" width="25%">Microsoft.Data.Sqlite</td><td align="right" valign="top" width="25%">10.0.14</td><td align="left" valign="top" width="50%">SQLite и полно&shy;тексто&shy;вый индекс FTS5.</td></tr>
<tr><td align="left" valign="top" width="25%">MsgReader</td><td align="right" valign="top" width="25%">6.2.0</td><td align="left" valign="top" width="50%">Импорт Outlook MSG.</td></tr>
<tr><td align="left" valign="top" width="25%">HtmlAgilityPack</td><td align="right" valign="top" width="25%">1.13.1</td><td align="left" valign="top" width="50%">Разбор и очистка HTML.</td></tr>
</tbody></table>
<details>
<summary><strong>🧰 Все пакеты и лицензии</strong></summary>

[Полный список: 18 пакетов](../docs/DEPENDENCIES.md) · [Машинный состав](../docs/DEPENDENCIES.json) · [Уведомления](../Лицензии/). Прямые версии заданы в проекте; отдельного NuGet lock-файла нет.

</details>
