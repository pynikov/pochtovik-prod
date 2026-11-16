# Компоненты и потоки данных

[Индекс](INDEX.md) · [Базы данных](DATABASE.md) · [Сборка](DEVELOPMENT.md)

Почтовый архив — один Windows-процесс с нативными формами WinForms. Только область HTML-письма использует Edge WebView2. Основной интерфейс, настройки и редакторы не являются веб-страницами. Встроенного веб-сервера и собственного удалённого API нет.

<table width="100%"><thead><tr><th width="250" align="left">Слой</th><th width="250" align="left">Компоненты</th><th width="500" align="left">Задача</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%">Запуск</td><td align="left" valign="top" width="25%"><code>Program</code>, <code>AppBrand</code></td><td align="left" valign="top" width="50%">Выбор архива, один процесс на архив, заго&shy;ловки и значок</td></tr>
<tr><td align="left" valign="top" width="25%">Интер&shy;фейс</td><td align="left" valign="top" width="25%"><code>MainForm</code>, <code>ClientMain</code>, <code>AllMailboxMain</code>, диалоги</td><td align="left" valign="top" width="50%">Папки, списки, дей&shy;ствия, про&shy;гресс и отмена</td></tr>
<tr><td align="left" valign="top" width="25%">Почта</td><td align="left" valign="top" width="25%"><code>SyncService</code>, <code>ImportService</code>, <code>SendingService</code></td><td align="left" valign="top" width="50%">Полу&shy;чение, импорт, отправка</td></tr>
<tr><td align="left" valign="top" width="25%">Прове&shy;ренная очистка</td><td align="left" valign="top" width="25%"><code>AllMailboxCleanup</code>, <code>ServerCleanupService</code></td><td align="left" valign="top" width="50%">После&shy;дова&shy;тельные ящики, снимок, про&shy;верка, удале&shy;ние UID</td></tr>
<tr><td align="left" valign="top" width="25%">Храни&shy;лище</td><td align="left" valign="top" width="25%"><code>ArchiveStore</code>, <code>ClientStore</code>, <code>MailActions</code>, <code>ReadState</code></td><td align="left" valign="top" width="50%">SQLite, поиск FTS5, локаль&shy;ные статусы и разме&shy;щение</td></tr>
<tr><td align="left" valign="top" width="25%">Файлы ящиков</td><td align="left" valign="top" width="25%"><code>MailboxFiles</code></td><td align="left" valign="top" width="50%">Пере&shy;носимые зеркала с ориги&shy;налами BLOB и провер&shy;кой акту&shy;ально&shy;сти</td></tr>
<tr><td align="left" valign="top" width="25%">HTML</td><td align="left" valign="top" width="25%"><code>SafeMailHtml</code>, <code>SafeHtmlView</code></td><td align="left" valign="top" width="50%">Очистка MIME/HTML, встро&shy;енные кар&shy;тинки, без&shy;опасная изоли&shy;рован&shy;ная нави&shy;гация</td></tr>
<tr><td align="left" valign="top" width="25%">Сеть</td><td align="left" valign="top" width="25%"><code>NetworkIO</code>, MailKit</td><td align="left" valign="top" width="50%">TLS, отмена и кон&shy;троль сете&shy;вого простоя</td></tr>
</tbody></table>


## Обмен и границы

<table width="100%"><thead><tr><th width="250" align="left">Поток</th><th width="250" align="left">Данные</th><th width="500" align="left">Условие</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%">Полу&shy;чение</td><td align="left" valign="top" width="25%">Почто&shy;вый сервер → MailKit → каталог и ориги&shy;налы</td><td align="left" valign="top" width="50%">IMAP или POP3, по запросу поль&shy;зова&shy;теля</td></tr>
<tr><td align="left" valign="top" width="25%">Зеркало</td><td align="left" valign="top" width="25%">Общий каталог + <code>objects</code> → <code>mailbox-ID.sqlite</code></td><td align="left" valign="top" width="50%">Акту&shy;аль&shy;ность опре&shy;деля&shy;ется реви&shy;зией; при несов&shy;падении поиск идёт через общий каталог</td></tr>
<tr><td align="left" valign="top" width="25%">Локаль&shy;ное дей&shy;ствие</td><td align="left" valign="top" width="25%">Поль&shy;зова&shy;тель → состояния / метки / размещение SQLite</td><td align="left" valign="top" width="50%">Прочте&shy;ние и перенос не меняют сервер&shy;ные папки</td></tr>
<tr><td align="left" valign="top" width="25%">HTML</td><td align="left" valign="top" width="25%">MIME → без&shy;опасная раз&shy;метка → WebView2</td><td align="left" valign="top" width="50%">Доку&shy;мент отдаётся из памяти; CID заме&shy;няются встро&shy;енными данными</td></tr>
<tr><td align="left" valign="top" width="25%">Внешняя кар&shy;тинка</td><td align="left" valign="top" width="25%">WebView2 → HTTP/HTTPS-источ&shy;ник изоб&shy;ражения</td><td align="left" valign="top" width="50%">Нужна сеть; скрипты, формы и внешние CSS отклю&shy;чены</td></tr>
<tr><td align="left" valign="top" width="25%">Отправка</td><td align="left" valign="top" width="25%">Редак&shy;тор → SMTP/TLS → резуль&shy;тат и локаль&shy;ные отправ&shy;ленные</td><td align="left" valign="top" width="50%">Неиз&shy;вестный резуль&shy;тат не повто&shy;ряется авто&shy;мати&shy;чески</td></tr>
<tr><td align="left" valign="top" width="25%">Очистка</td><td align="left" valign="top" width="25%">Полный архив → прове&shy;ренный снимок → IMAP UIDPLUS</td><td align="left" valign="top" width="50%">Только после про&shy;верки, с явным под&shy;твер&shy;ждением</td></tr>
<tr><td align="left" valign="top" width="25%">Импорт PST</td><td align="left" valign="top" width="25%">Копия PST → Outlook COM → MSG/MIME → архив</td><td align="left" valign="top" width="50%">Клас&shy;сиче&shy;ский Outlook в Windows</td></tr>
</tbody></table>


## Фоновая работа

Синхронизация, импорт, отправка и обновление зеркал выполняются задачами внутри процесса. Пользователь запускает их кнопками; отдельной службы, cron, systemd, постоянного демона и расписания нет. Mutex ограничивает повторный запуск на одном архиве. Операция блокирует конфликтующие команды интерфейса и предоставляет отмену; уже завершённые изменения не превращаются в общую откатываемую транзакцию.

В опубликованном EXE .NET упакован вместе с программой, WebView2 Runtime устанавливается отдельно. GitHub, Python, SVG-генератор и документационный CI нужны сопровождению репозитория и не входят в рабочий путь пользователя.
