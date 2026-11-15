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

<table width="100%"><thead><tr><th align="left" width="250">Параметр</th><th align="left" width="450">Вход / результат</th><th align="left" width="300">Инициатор</th></tr></thead><tbody>
<tr><td><code>--archive &lt;path&gt;</code></td><td>Другая папка архива; влияет на обычный запуск и диагностику</td><td>Пользователь / сопровождение</td></tr>
<tr><td><code>--preview-self-test &lt;dir&gt;</code></td><td>Тестовый архив, HTML/CID, внешний локальный HTTP-источник, счётчики, список</td><td>Разработчик</td></tr>
<tr><td><code>--client-self-test &lt;dir&gt;</code></td><td>Изолированные контакты, правила, SMTP fixture, HTML и защита паролей</td><td>Разработчик</td></tr>
<tr><td><code>--polish-self-test &lt;dir&gt;</code></td><td>Снимки окон и проверки редакторов/заголовков</td><td>Разработчик</td></tr>
<tr><td><code>--html-self-test &lt;dir&gt;</code></td><td>Отдельный HTML-предпросмотр и диагностика WebView2</td><td>Разработчик</td></tr>
<tr><td><code>--self-test &lt;dir&gt;</code></td><td>Импорт, поиск и нагрузочный тест на 18 000 тестовых писем</td><td>Разработчик</td></tr>
<tr><td><code>--fixtures &lt;dir&gt;</code></td><td>Дополнительные тестовые MSG при <code>--self-test</code></td><td>Разработчик</td></tr>
<tr><td><code>--protocol-self-test &lt;dir&gt;</code></td><td>Локальные протокольные проверки</td><td>Разработчик</td></tr>
<tr><td><code>--all-mailbox-self-test &lt;dir&gt;</code></td><td>Проверки последовательной очистки всех ящиков на fixture</td><td>Разработчик</td></tr>
<tr><td><code>--cleanup-self-test &lt;dir&gt;</code></td><td>Проверки сохранности и очистки на тестовом сервере</td><td>Разработчик</td></tr>
<tr><td><code>--password-self-test &lt;dir&gt;</code></td><td>Проверки переносимых и Windows-защищённых секретов</td><td>Разработчик</td></tr>
<tr><td><code>--render-ui &lt;dir&gt;</code></td><td>Снимки размеров окна, функциональные UI, перемещение, прочтение; нужен тестовый архив с ящиком</td><td>Разработчик</td></tr>
<tr><td><code>--migrate-passwords &lt;report&gt;</code></td><td>Сводка читаемости форматов; архив открывается, миграция следует политике хранилища</td><td>Сопровождение</td></tr>
<tr><td><code>--sync-account &lt;account-file&gt; &lt;report&gt;</code></td><td>Настройки Account в JSON → добавление/обновление ящика и реальная синхронизация; меняет архив</td><td>Сопровождение</td></tr>
<tr><td><code>--server-inventory &lt;accounts-file&gt; &lt;report&gt;</code></td><td>Реальный опрос сервера по переданным настройкам</td><td>Сопровождение</td></tr>
<tr><td><code>--inspect-archive &lt;report&gt;</code></td><td>Диагностика архива</td><td>Сопровождение</td></tr>
<tr><td><code>--build-mailbox-files &lt;report&gt;</code></td><td>Создание/обновление файлов ящиков</td><td>Сопровождение</td></tr>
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
