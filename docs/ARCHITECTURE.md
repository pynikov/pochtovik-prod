# Компоненты и потоки данных

[Индекс](INDEX.md) · [Базы данных](DATABASE.md) · [Сборка](DEVELOPMENT.md)

Почтовый архив — один Windows-процесс с нативными формами WinForms. Только область HTML-письма использует Edge WebView2. Основной интерфейс, настройки и редакторы не являются веб-страницами. Встроенного веб-сервера и собственного удалённого API нет.

<table width="100%"><thead><tr><th width="250" align="left">Слой</th><th width="250" align="left">Компо<wbr>ненты</th><th width="500" align="left">Отве<wbr>тстве<wbr>нность</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%">Запуск</td><td align="left" valign="top" width="25%"><code>Program</code>, <code>App<wbr>Brand</code></td><td align="left" valign="top" width="50%">Выбор архива, один процесс на архив, заголо<wbr>вки и значок</td></tr>
<tr><td align="left" valign="top" width="25%">Инте<wbr>рфейс</td><td align="left" valign="top" width="25%"><code>Main<wbr>Form</code>, <code>Client<wbr>Main</code>, <code>All<wbr>Mailbox<wbr>Main</code>, диалоги</td><td align="left" valign="top" width="50%">Папки, списки, действия, прогресс и отмена</td></tr>
<tr><td align="left" valign="top" width="25%">Почта</td><td align="left" valign="top" width="25%"><code>Sync<wbr>Service</code>, <code>Import<wbr>Service</code>, <code>Sending<wbr>Service</code></td><td align="left" valign="top" width="50%">Получе<wbr>ние, импорт, отправка</td></tr>
<tr><td align="left" valign="top" width="25%">Прове<wbr>ренная очистка</td><td align="left" valign="top" width="25%"><code>All<wbr>Mailbox<wbr>Cleanup</code>, <code>Server<wbr>Cleanup<wbr>Service</code></td><td align="left" valign="top" width="50%">После<wbr>довате<wbr>льные ящики, снимок, проверка, удаление UID</td></tr>
<tr><td align="left" valign="top" width="25%">Храни<wbr>лище</td><td align="left" valign="top" width="25%"><code>Archive<wbr>Store</code>, <code>Client<wbr>Store</code>, <code>Mail<wbr>Actions</code>, <code>Read<wbr>State</code></td><td align="left" valign="top" width="50%">SQLite, поиск FTS5, лока<wbr>льные статусы и разме<wbr>щение</td></tr>
<tr><td align="left" valign="top" width="25%">Файлы ящиков</td><td align="left" valign="top" width="25%"><code>Mailbox<wbr>Files</code></td><td align="left" valign="top" width="50%">Перено<wbr>симые зеркала с ориги<wbr>налами BLOB и прове<wbr>ркой актуа<wbr>льности</td></tr>
<tr><td align="left" valign="top" width="25%">HTML</td><td align="left" valign="top" width="25%"><code>Safe<wbr>Mail<wbr>Html</code>, <code>Safe<wbr>Html<wbr>View</code></td><td align="left" valign="top" width="50%">Очистка MIME/<wbr>HTML, встрое<wbr>нные картинки, безопа<wbr>сная изоли<wbr>рованная навига<wbr>ция</td></tr>
<tr><td align="left" valign="top" width="25%">Сеть</td><td align="left" valign="top" width="25%"><code>Network<wbr>IO</code>, Mail<wbr>Kit</td><td align="left" valign="top" width="50%">TLS, отмена и контроль сетевого простоя</td></tr>
</tbody></table>


## Обмен и границы

<table width="100%"><thead><tr><th width="250" align="left">Поток</th><th width="250" align="left">Данные и напра<wbr>вление</th><th width="500" align="left">Условие</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%">Получе<wbr>ние</td><td align="left" valign="top" width="25%">Почтовый сервер → Mail<wbr>Kit → каталог и ориги<wbr>налы</td><td align="left" valign="top" width="50%">IMAP или POP3, по запросу пользо<wbr>вателя</td></tr>
<tr><td align="left" valign="top" width="25%">Зеркало</td><td align="left" valign="top" width="25%">Общий каталог + <code>objects</code> → <code>mailbox-<wbr>ID.<wbr>sqlite</code></td><td align="left" valign="top" width="50%">Актуа<wbr>льность опреде<wbr>ляется ревизией; при несо<wbr>впадении поиск идёт через общий каталог</td></tr>
<tr><td align="left" valign="top" width="25%">Лока<wbr>льное действие</td><td align="left" valign="top" width="25%">Пользо<wbr>ватель → состоя<wbr>ния/<wbr>метки/<wbr>разме<wbr>щение SQLite</td><td align="left" valign="top" width="50%">Прочте<wbr>ние и перенос не меняют серве<wbr>рные папки</td></tr>
<tr><td align="left" valign="top" width="25%">HTML</td><td align="left" valign="top" width="25%">MIME → безопа<wbr>сная разметка → Web<wbr>View2</td><td align="left" valign="top" width="50%">Документ отдаётся из памяти; CID заменя<wbr>ются встрое<wbr>нными данными</td></tr>
<tr><td align="left" valign="top" width="25%">Внешняя картинка</td><td align="left" valign="top" width="25%">Web<wbr>View2 → HTTP/<wbr>HTTPS-<wbr>источник изобра<wbr>жения</td><td align="left" valign="top" width="50%">Нужна сеть; скрипты, формы и внешние CSS отклю<wbr>чены</td></tr>
<tr><td align="left" valign="top" width="25%">Отправка</td><td align="left" valign="top" width="25%">Редактор → SMTP/<wbr>TLS → резу<wbr>льтат и лока<wbr>льные отпра<wbr>вленные</td><td align="left" valign="top" width="50%">Неизве<wbr>стный резу<wbr>льтат не повто<wbr>ряется автома<wbr>тически</td></tr>
<tr><td align="left" valign="top" width="25%">Очистка</td><td align="left" valign="top" width="25%">Полный архив → прове<wbr>ренный снимок → IMAP UIDPLUS</td><td align="left" valign="top" width="50%">Только после проверки, с явным подтве<wbr>рждением</td></tr>
<tr><td align="left" valign="top" width="25%">Импорт PST</td><td align="left" valign="top" width="25%">Копия PST → Outlook COM → MSG/<wbr>MIME → архив</td><td align="left" valign="top" width="50%">Класси<wbr>ческий Outlook в Windows</td></tr>
</tbody></table>


## Фоновая работа

Синхронизация, импорт, отправка и обновление зеркал выполняются задачами внутри процесса. Пользователь запускает их кнопками; отдельной службы, cron, systemd, постоянного демона и расписания нет. Mutex ограничивает повторный запуск на одном архиве. Операция блокирует конфликтующие команды интерфейса и предоставляет отмену; уже завершённые изменения не превращаются в общую откатываемую транзакцию.

В опубликованном EXE .NET упакован вместе с программой, WebView2 Runtime устанавливается отдельно. GitHub, Python, SVG-генератор и документационный CI нужны сопровождению репозитория и не входят в рабочий путь пользователя.
