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

<table width="100%"><thead><tr><th width="250" align="left">Параметр</th><th width="250" align="left">Вход / резу<wbr>льтат</th><th width="500" align="left">Инициа<wbr>тор</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>--<wbr>archive &lt;path&gt;</code></td><td align="left" valign="top" width="25%">Другая папка архива; влияет на обычный запуск и диагно<wbr>стику</td><td align="left" valign="top" width="50%">Пользо<wbr>ватель / сопро<wbr>вождение</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--<wbr>preview-<wbr>self-<wbr>test &lt;dir&gt;</code></td><td align="left" valign="top" width="25%">Тестовый архив, HTML/<wbr>CID, внешний лока<wbr>льный HTTP-<wbr>источник, счётчики, список</td><td align="left" valign="top" width="50%">Разра<wbr>ботчик</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--<wbr>client-<wbr>self-<wbr>test &lt;dir&gt;</code></td><td align="left" valign="top" width="25%">Изоли<wbr>рованные контакты, правила, SMTP fixture, HTML и защита паролей</td><td align="left" valign="top" width="50%">Разра<wbr>ботчик</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--<wbr>polish-<wbr>self-<wbr>test &lt;dir&gt;</code></td><td align="left" valign="top" width="25%">Снимки окон и проверки реда<wbr>кторов/<wbr>заголо<wbr>вков</td><td align="left" valign="top" width="50%">Разра<wbr>ботчик</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--<wbr>html-<wbr>self-<wbr>test &lt;dir&gt;</code></td><td align="left" valign="top" width="25%">Отде<wbr>льный HTML-<wbr>предп<wbr>росмотр и диагно<wbr>стика Web<wbr>View2</td><td align="left" valign="top" width="50%">Разра<wbr>ботчик</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--<wbr>self-<wbr>test &lt;dir&gt;</code></td><td align="left" valign="top" width="25%">Импорт, поиск и нагру<wbr>зочный тест на 18 000 тестовых писем</td><td align="left" valign="top" width="50%">Разра<wbr>ботчик</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--<wbr>fixtures &lt;dir&gt;</code></td><td align="left" valign="top" width="25%">Допо<wbr>лните<wbr>льные тестовые MSG при <code>--<wbr>self-<wbr>test</code></td><td align="left" valign="top" width="50%">Разра<wbr>ботчик</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--<wbr>protocol-<wbr>self-<wbr>test &lt;dir&gt;</code></td><td align="left" valign="top" width="25%">Лока<wbr>льные прото<wbr>кольные проверки</td><td align="left" valign="top" width="50%">Разра<wbr>ботчик</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--<wbr>all-<wbr>mailbox-<wbr>self-<wbr>test &lt;dir&gt;</code></td><td align="left" valign="top" width="25%">Проверки после<wbr>довате<wbr>льной очистки всех ящиков на fixture</td><td align="left" valign="top" width="50%">Разра<wbr>ботчик</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--<wbr>cleanup-<wbr>self-<wbr>test &lt;dir&gt;</code></td><td align="left" valign="top" width="25%">Проверки сохра<wbr>нности и очистки на тестовом сервере</td><td align="left" valign="top" width="50%">Разра<wbr>ботчик</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--<wbr>password-<wbr>self-<wbr>test &lt;dir&gt;</code></td><td align="left" valign="top" width="25%">Проверки перено<wbr>симых и Windows-<wbr>защищё<wbr>нных секретов</td><td align="left" valign="top" width="50%">Разра<wbr>ботчик</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--<wbr>render-<wbr>ui &lt;dir&gt;</code></td><td align="left" valign="top" width="25%">Снимки размеров окна, функци<wbr>ональные UI, переме<wbr>щение, прочте<wbr>ние; нужен тестовый архив с ящиком</td><td align="left" valign="top" width="50%">Разра<wbr>ботчик</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--<wbr>migrate-<wbr>passwo<wbr>rds &lt;report&gt;</code></td><td align="left" valign="top" width="25%">Сводка читае<wbr>мости форматов; архив откры<wbr>вается, миграция следует политике храни<wbr>лища</td><td align="left" valign="top" width="50%">Сопро<wbr>вождение</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--<wbr>sync-<wbr>account &lt;account-<wbr>file&gt; &lt;report&gt;</code></td><td align="left" valign="top" width="25%">Настро<wbr>йки Account в JSON → доба<wbr>вление/<wbr>обно<wbr>вление ящика и реальная синхро<wbr>низация; меняет архив</td><td align="left" valign="top" width="50%">Сопро<wbr>вождение</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--<wbr>server-<wbr>inve<wbr>ntory &lt;accounts-<wbr>file&gt; &lt;report&gt;</code></td><td align="left" valign="top" width="25%">Реальный опрос сервера по переда<wbr>нным настро<wbr>йкам</td><td align="left" valign="top" width="50%">Сопро<wbr>вождение</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--<wbr>inspect-<wbr>archive &lt;report&gt;</code></td><td align="left" valign="top" width="25%">Диагно<wbr>стика архива</td><td align="left" valign="top" width="50%">Сопро<wbr>вождение</td></tr>
<tr><td align="left" valign="top" width="25%"><code>--<wbr>build-<wbr>mailbox-<wbr>files &lt;report&gt;</code></td><td align="left" valign="top" width="25%">Создание/<wbr>обно<wbr>вление файлов ящиков</td><td align="left" valign="top" width="50%">Сопро<wbr>вождение</td></tr>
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

<table width="100%"><thead><tr><th width="250" align="left">Техно<wbr>логия / компо<wbr>нент</th><th width="250" align="left">Версия</th><th width="500" align="left">Приме<wbr>нение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%">C# / .<wbr>NET</td><td align="left" valign="top" width="25%">10.0.14 runtime</td><td align="left" valign="top" width="50%">Win<wbr>Forms; само<wbr>стояте<wbr>льная Windows x64-<wbr>публи<wbr>кация.</td></tr>
<tr><td align="left" valign="top" width="25%">SDK .<wbr>NET</td><td align="right" valign="top" width="25%">10.0.404</td><td align="left" valign="top" width="50%">Сборка и публи<wbr>кация, пользо<wbr>вателю не нужен.</td></tr>
<tr><td align="left" valign="top" width="25%">Micro<wbr>soft.<wbr>Web.<wbr>Web<wbr>View2</td><td align="right" valign="top" width="25%">1.0.4314.35</td><td align="left" valign="top" width="50%">HTML-<wbr>предп<wbr>росмотр; нужен отде<wbr>льный Web<wbr>View2 Runtime.</td></tr>
<tr><td align="left" valign="top" width="25%">Mail<wbr>Kit / Mime<wbr>Kit</td><td align="right" valign="top" width="25%">4.18.2</td><td align="left" valign="top" width="50%">IMAP, POP3, SMTP и MIME.</td></tr>
<tr><td align="left" valign="top" width="25%">Micro<wbr>soft.<wbr>Data.<wbr>Sqlite</td><td align="right" valign="top" width="25%">10.0.14</td><td align="left" valign="top" width="50%">SQLite и полно<wbr>тексто<wbr>вый индекс FTS5.</td></tr>
<tr><td align="left" valign="top" width="25%">Msg<wbr>Reader</td><td align="right" valign="top" width="25%">6.2.0</td><td align="left" valign="top" width="50%">Импорт Outlook MSG.</td></tr>
<tr><td align="left" valign="top" width="25%">Html<wbr>Agility<wbr>Pack</td><td align="right" valign="top" width="25%">1.13.1</td><td align="left" valign="top" width="50%">Разбор и очистка HTML.</td></tr>
</tbody></table>
<details>
<summary><strong>🧰 Все пакеты и лицензии</strong></summary>

[Полный список: 18 пакетов](../docs/DEPENDENCIES.md) · [Машинный состав](../docs/DEPENDENCIES.json) · [Уведомления](../Лицензии/). Прямые версии заданы в проекте; отдельного NuGet lock-файла нет.

</details>
