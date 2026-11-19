<p align="center"><img src="docs/assets/product-mark.svg" width="112" alt="Почтовый архив — значок почты"></p>
<h1 align="center">Почтовый архив</h1>
<p align="center"><strong>Помогает пользователям Windows собирать письма из разных ящиков и искать их в локальном архиве.</strong></p>
<p align="center"><strong>Версия 2.3.0</strong> · Почтовый клиент и архив для Windows x64</p>
<p align="center"><a href="https://github.com/pynikov/pochtovik-prod/releases/tag/v2.3.0"><strong>📦 Скачать для Windows</strong></a> · <a href="#install"><strong>🛠️ Установка</strong></a> · <a href="#docs"><strong>📚 Документация</strong></a></p>

<a id="sections"></a>

### Разделы

<table align="center" width="100%">
<tr>
<td align="center" width="25%"><a href="#overview"><picture><source media="(max-width:600px)" srcset="docs/assets/menu/01-mobile.svg"><img src="docs/assets/menu/01.svg" width="160" alt="📌 Обзор"></picture></a></td>
<td align="center" width="25%"><a href="#install"><picture><source media="(max-width:600px)" srcset="docs/assets/menu/08-mobile.svg"><img src="docs/assets/menu/08.svg" width="160" alt="🛠️ Установка"></picture></a></td>
<td align="center" width="25%"><a href="#screens"><picture><source media="(max-width:600px)" srcset="docs/assets/menu/02-mobile.svg"><img src="docs/assets/menu/02.svg" width="160" alt="💻 Экраны"></picture></a></td>
<td align="center" width="25%"><a href="#architecture"><picture><source media="(max-width:600px)" srcset="docs/assets/menu/03-mobile.svg"><img src="docs/assets/menu/03.svg" width="160" alt="🧭 Архитектура"></picture></a></td>
</tr>
<tr>
<td align="center" width="25%"><a href="#structure"><picture><source media="(max-width:600px)" srcset="docs/assets/menu/04-mobile.svg"><img src="docs/assets/menu/04.svg" width="160" alt="📂 Структура"></picture></a></td>
<td align="center" width="25%"><a href="#components"><picture><source media="(max-width:600px)" srcset="docs/assets/menu/10-mobile.svg"><img src="docs/assets/menu/10.svg" width="160" alt="🔧 Компоненты"></picture></a></td>
<td align="center" width="25%"><a href="#stack"><picture><source media="(max-width:600px)" srcset="docs/assets/menu/06-mobile.svg"><img src="docs/assets/menu/06.svg" width="160" alt="🧰 Технологии"></picture></a></td>
<td align="center" width="25%"><a href="#data"><picture><source media="(max-width:600px)" srcset="docs/assets/menu/07-mobile.svg"><img src="docs/assets/menu/07.svg" width="160" alt="💾 Данные"></picture></a></td>
</tr>
<tr>
<td align="center" width="25%"><a href="#history"><picture><source media="(max-width:600px)" srcset="docs/assets/menu/11-mobile.svg"><img src="docs/assets/menu/11.svg" width="160" alt="🕘 История"></picture></a></td>
<td align="center" width="25%"><a href="#docs"><picture><source media="(max-width:600px)" srcset="docs/assets/menu/12-mobile.svg"><img src="docs/assets/menu/12.svg" width="160" alt="📚 Документация"></picture></a></td>
</tr>
</table>

---

<a id="overview"></a>
<a id="-описание-приложения"></a>

## 📌 Обзор

**Почтовый архив** сохраняет переписку на компьютере и помогает найти нужное письмо, прочитать его, сохранить вложение и ответить. Программа подходит для личной и рабочей почты: несколько ящиков доступны в одном окне, сохранённые письма можно читать без подключения к серверу.

**Рабочий путь:** подключить ящик или импортировать файлы → сохранить письма → найти и прочитать → разложить по папкам, ответить или экспортировать. При необходимости подтверждённые сохранённые письма можно удалить с IMAP-сервера после создания и проверки полной резервной копии.

<p align="center"><a href="docs/assets/workflow.svg"><picture><source media="(max-width:600px)" srcset="docs/assets/mobile/workflow.svg"><img src="docs/assets/workflow.svg" width="1000" alt="Рабочий путь: подключение, хранение, чтение, ответ и экспорт"></picture></a></p>
<table width="100%"><thead><tr><th width="330" align="left">Направление</th><th width="670" align="left">Что получает пользователь</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="33%">Полу&shy;чение и импорт</td><td align="left" valign="top" width="67%">IMAP и POP3; EML, MBOX/Thunderbird, MSG; PST через клас&shy;сиче&shy;ский Outlook.</td></tr>
<tr><td align="left" valign="top" width="33%">Общий список</td><td align="left" valign="top" width="67%">Входя&shy;щие всех ящиков; осталь&shy;ные папки откры&shy;ваются отдельно.</td></tr>
<tr><td align="left" valign="top" width="33%">Чтение и поиск</td><td align="left" valign="top" width="67%">Полно&shy;тексто&shy;вый поиск, HTML и текст, вложе&shy;ния и исход&shy;ные письма.</td></tr>
<tr><td align="left" valign="top" width="33%">Порядок</td><td align="left" valign="top" width="67%">Локаль&shy;ные папки, непро&shy;читан&shy;ные, избран&shy;ное, теги, цвет и правила.</td></tr>
<tr><td align="left" valign="top" width="33%">Пере&shy;писка</td><td align="left" valign="top" width="67%">SMTP, ответ, пере&shy;сылка, подписи, черно&shy;вики и контакты.</td></tr>
<tr><td align="left" valign="top" width="33%">Хране&shy;ние</td><td align="left" valign="top" width="67%">Локаль&shy;ный архив, файлы ящиков, прове&shy;ренная копия перед очист&shy;кой сервера.</td></tr>
</tbody></table>

Доступ определяется пользователем Windows и доступом к файлам. Для получения, отправки и внешних картинок нужна сеть; чтение сохранённых писем и поиск работают локально. [Все функции и ограничения](docs/USER_GUIDE.md).

<a id="features"></a>

<a id="-работа-с-письмами"></a>

### Работа с письмами
<table width="100%"><thead><tr><th width="330" align="left">Задача</th><th width="670" align="left">Действие и результат</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="33%">Найти письмо</td><td align="left" valign="top" width="67%">Текст, отпра&shy;витель, тема, даты, вложе&shy;ния; точный email через кон&shy;текст&shy;ное меню.</td></tr>
<tr><td align="left" valign="top" width="33%">Прочи&shy;тать</td><td align="left" valign="top" width="67%">HTML с картин&shy;ками или текст; отдель&shy;ные инди&shy;каторы вложе&shy;ния и прочтения.</td></tr>
<tr><td align="left" valign="top" width="33%">Выбрать несколько</td><td align="left" valign="top" width="67%">Чек&shy;боксы, текущая стра&shy;ница либо все найден&shy;ные на всех страницах.</td></tr>
<tr><td align="left" valign="top" width="33%">Отме&shy;тить прочте&shy;ние</td><td align="left" valign="top" width="67%">Кнопки, Ctrl+Q / Ctrl+U, «Прочи&shy;тать все» в текущей области.</td></tr>
<tr><td align="left" valign="top" width="33%">Разло&shy;жить</td><td align="left" valign="top" width="67%">Локаль&shy;ная папка своего ящика, избран&shy;ное, теги, цвет и правила.</td></tr>
<tr><td align="left" valign="top" width="33%">Удалить локально</td><td align="left" valign="top" width="67%">В «Удалён&shy;ные», восста&shy;новить либо удалить навсе&shy;гда после подтверждения.</td></tr>
<tr><td align="left" valign="top" width="33%">Сохра&shy;нить</td><td align="left" valign="top" width="67%">Вложе&shy;ние, EML, исход&shy;ный MSG, копи&shy;рование текста, анали&shy;тика CSV.</td></tr>
<tr><td align="left" valign="top" width="33%">Отве&shy;тить</td><td align="left" valign="top" width="67%">Новое письмо, ответ, пере&shy;сылка, подпись, черно&shy;вики, общий и личный справочник.</td></tr>
</tbody></table>
<details>
<summary><strong>✉️ Получение и очистка IMAP</strong></summary>

«Синхронизация» получает почту выбранного ящика. «Скачать и очистить всё» последовательно обрабатывает все IMAP-ящики независимо от выделения.

Загрузка → сохранение → полная резервная копия → проверка → удаление подтверждённых UID → контрольная синхронизация. Нужны подтверждение и UIDPLUS. POP3 и локальные ящики не очищаются. Ошибка проверки не разрешает удаление соответствующего ящика. Отмена не возвращает уже удалённые серверные письма. [Подробный порядок](docs/USER_GUIDE.md#получение-и-очистка-сервера).
</details>
<details>
<summary><strong>✉️ Отправка и ограничения</strong></summary>

SMTP требует TLS 1.2+. Подтверждённая отправка сохраняется в локальных отправленных; серверная IMAP-папка автоматически не обновляется. При неизвестном результате автоматического повтора нет. OAuth2 и прямой OST-импорт не реализованы; PST требует классического Outlook. [Полный каталог команд](docs/USER_GUIDE.md).
</details>


<p align="right"><a href="#sections">↑ К разделам</a></p>

---

<a id="install"></a>
<a id="installation"></a>
<a id="-установка-и-перенос"></a>

## 🛠️ Установка

[Инструкция по установке и обновлению](docs/INSTALL.md).

1. Скачайте [portable-выпуск 2.3.0 для Windows x64](https://github.com/pynikov/pochtovik-prod/releases/tag/v2.3.0) либо [соберите из исходников](docs/DEVELOPMENT.md).
2. Разместите его в отдельной папке с правом записи и запустите.
3. В меню «Клиент» добавьте ящик или импортируйте письма.

В [Releases](https://github.com/pynikov/pochtovik-prod/releases/tag/v2.3.0) доступны portable ZIP, исходники и SHA256SUMS.txt. Для работы не нужны Git, SDK или Python; HTML использует Edge WebView2 Runtime. Для переноса закройте программу и скопируйте EXE и всю папку `Данные/Архив`. При обновлении заменяется только EXE, пользовательские данные сохраняются.

Полные снимки перед очисткой IMAP создаются каждый раз и автоматически не удаляются. Проверяйте их размер и храните нужные копии отдельно. [Установка, перенос и безопасное восстановление](docs/OPERATIONS.md).

<p align="right"><a href="#sections">↑ К разделам</a></p>

---

<a id="screens"></a>
<a id="-основные-экраны"></a>

## 💻 Основные экраны

Оригинальные экраны версии 2.3.0 от 15.11.2026. Везде использованы вымышленные данные; это нативная программа Windows, HTML показан отдельным фрагментом области чтения. [Полный каталог: 19 снимков](docs/SCREENSHOTS.md) · [Карта окон и состояний](docs/UI_MAP.md).

<details>
<summary><strong>💻 Список входящих</strong></summary>

Компактный список с тестовым письмом. Роль: локальный пользователь Windows.

<p align="center"><a href="screenshots/2.3.0/mail-list.png"><img src="screenshots/2.3.0/mail-list.png" width="900" alt="Список входящих: Компактный список с тестовым письмом"></a></p>
</details>
<details>
<summary><strong>💻 HTML-предпросмотр</strong></summary>

Встроенное и внешнее тестовые изображения, фрагмент области чтения. Роль: локальный пользователь Windows.

<p align="center"><a href="screenshots/2.3.0/html.png"><img src="screenshots/2.3.0/html.png" width="900" alt="HTML-предпросмотр: Встроенное и внешнее тестовые изображения, фрагмент области чтения"></a></p>
</details>
<details>
<summary><strong>💻 Редактор отправки</strong></summary>

Тестовые адресаты, без реальной отправки. Роль: локальный пользователь Windows.

<p align="center"><a href="screenshots/2.3.0/compose-filled.png"><img src="screenshots/2.3.0/compose-filled.png" width="900" alt="Редактор отправки: Тестовые адресаты, без реальной отправки"></a></p>
</details>

<details>
<summary><strong>💻 Настройки ящика</strong></summary>

Тестовый IMAP-аккаунт, пароль скрыт. Роль: локальный пользователь Windows.

<p align="center"><a href="screenshots/2.3.0/account.png"><img src="screenshots/2.3.0/account.png" width="900" alt="Настройки ящика: Тестовый IMAP-аккаунт, пароль скрыт"></a></p>
</details>


<p align="right"><a href="#sections">↑ К разделам</a></p>

---

<a id="architecture"></a>
<a id="-архитектура-приложения"></a>

## 🧭 Архитектура

Почтовые службы загружают и отправляют письма, архив сохраняет оригиналы, а интерфейс выполняет поиск и показывает вложения.

<p align="center"><a href="docs/assets/product.svg"><picture><source media="(max-width:600px)" srcset="docs/assets/mobile/product.svg"><img src="docs/assets/product.svg" width="1000" alt="Пользователь Windows, локальные модули и внешние почтовые сервисы"></picture></a></p>
<p align="center"><a href="docs/assets/components.svg"><picture><source media="(max-width:600px)" srcset="docs/assets/mobile/components.svg"><img src="docs/assets/components.svg" width="1000" alt="Каталог SQLite, оригиналы, зеркала ящиков и проверенная очистка"></picture></a></p>

WinForms отвечает за основное окно и редакторы; Edge WebView2 — только за HTML-письмо. Получение и отправка обращаются к вашим почтовым серверам. Собственного веб-сервера и удалённого API у программы нет.

<table width="100%"><thead><tr><th width="330" align="left">Компонент</th><th width="670" align="left">Назначение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="33%">Интер&shy;фейс</td><td align="left" valign="top" width="67%">Папки, список, про&shy;смотр, редак&shy;торы, про&shy;гресс и отмена.</td></tr>
<tr><td align="left" valign="top" width="33%">Почто&shy;вые опера&shy;ции</td><td align="left" valign="top" width="67%">Полу&shy;чение IMAP/POP3, SMTP, импорт файлов и PST через Outlook COM.</td></tr>
<tr><td align="left" valign="top" width="33%">Храни&shy;лище</td><td align="left" valign="top" width="67%">Общий каталог SQLite, FTS5, ориги&shy;налы и файлы ящиков.</td></tr>
<tr><td align="left" valign="top" width="33%">Очистка сервера</td><td align="left" valign="top" width="67%">Прове&shy;ренный снимок, сверка UID и удале&shy;ние только под&shy;твер&shy;ждённых писем.</td></tr>
</tbody></table>

[Полный состав компонентов и потоков](docs/ARCHITECTURE.md). Отдельной службы и автоматического расписания синхронизации нет.

<p align="right"><a href="#sections">↑ К разделам</a></p>

---

<a id="structure"></a>
<a id="-структура-репозитория"></a>

## 📂 Структура проекта

Исходники WinForms и проверки находятся в `src/`. Папки `docs/` и `screenshots/` содержат руководства и снимки окон.

<p align="center"><a href="docs/assets/structure.svg"><picture><source media="(max-width:600px)" srcset="docs/assets/mobile/structure.svg"><img src="docs/assets/structure.svg" width="1000" alt="Состав ветки main: исходники, документация, снимки и инструменты проверки"></picture></a></p>
<table width="100%"><thead><tr><th width="330" align="left">Путь</th><th width="670" align="left">Назначение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="33%"><code>src/</code></td><td align="left" valign="top" width="67%">C#-прило&shy;жение, встро&shy;енные про&shy;верки, знак и сцена&shy;рий сборки.</td></tr>
<tr><td align="left" valign="top" width="33%"><code>docs/</code></td><td align="left" valign="top" width="67%">Инструк&shy;ции, схемы, модель данных и полные реестры.</td></tr>
<tr><td align="left" valign="top" width="33%"><code>screenshots/2.3.0/</code></td><td align="left" valign="top" width="67%">Ориги&shy;нальные экраны с вымыш&shy;ленными данными.</td></tr>
<tr><td align="left" valign="top" width="33%"><code>tools/ · tests/ · .github/</code></td><td align="left" valign="top" width="67%">Гене&shy;раторы доку&shy;мента&shy;ции, про&shy;верки и GitHub Actions.</td></tr>
<tr><td align="left" valign="top" width="33%"><code>Лицензии/ · NOTICE</code></td><td align="left" valign="top" width="67%">Уведом&shy;ления компо&shy;нентов и сведе&shy;ния об авторстве.</td></tr>
</tbody></table>
<details>
<summary><strong>📂 Полное дерево и назначение каждого файла</strong></summary>

[Все каталоги и точные количества](docs/STRUCTURE.md) · [Каждый файл](docs/FILE_CATALOG.md) · [Машинный реестр](docs/REPOSITORY_INVENTORY.json).

Учитываются Git-файлы ветки `main`. Корень указан отдельно; прямые и рекурсивные количества различены. Базы, письма, пароли, EXE, кеши и результаты тестов в Git не входят.
</details>

<p align="right"><a href="#sections">↑ К разделам</a></p>

---

<a id="components"></a>
<a id="development"></a>
<a id="-разработка-и-сопровождение"></a>

## 🔧 Компоненты

Исходники: [src](src/). Сборка: `src/Собрать.ps1`, .NET 10 SDK; результат — самостоятельный Windows x64 EXE. Данные пользователя и сборочные артефакты исключены из Git.

Встроенные проверки используют отдельные тестовые архивы и локальные почтовые/HTTP-серверы. Документационные проверки сверяют ссылки, графику, реестры и состав репозитория; они не подтверждают доставку почты или состояние рабочей базы.

[Сборка, все CLI-параметры и проверки](docs/DEVELOPMENT.md) · [Полный каталог компонентов](docs/FILE_CATALOG.md) · [GitHub Actions](.github/workflows/documentation.yml).

<p align="right"><a href="#sections">↑ К разделам</a></p>

---

<a id="stack"></a>
<a id="technologies"></a>
<a id="-технологии-разработки"></a>

## 🧰 Технологии

Программа на C# и .NET показывает письма в Windows Forms и хранит локальный каталог с полнотекстовым поиском в SQLite.

<p align="center"><picture>
  <source media="(max-width:600px)" srcset="docs/assets/technologies-mobile.svg">
  <img src="docs/assets/technologies.svg" width="1028" alt="Технологии проекта">
</picture></p>

<details>
<summary>Технология / Применение</summary>

<table width="100%">
<thead><tr><th width="330" align="left">Технология</th><th width="670" align="left">Применение</th></tr></thead>
<tbody>
<tr><td align="left" valign="top" width="33%">C#</td><td align="left" valign="top" width="67%">Интер&shy;фейс почто&shy;вого клиента, импорт и обра&shy;ботка писем.</td></tr>
<tr><td align="left" valign="top" width="33%">.NET</td><td align="left" valign="top" width="67%">Само&shy;стоя&shy;тельная сборка для Windows x64 со средой .NET 10.0.14.</td></tr>
<tr><td align="left" valign="top" width="33%">Windows</td><td align="left" valign="top" width="67%">Окна прило&shy;жения на Windows Forms и защита сохранённых паролей через DPAPI.</td></tr>
<tr><td align="left" valign="top" width="33%">SQLite</td><td align="left" valign="top" width="67%">Локаль&shy;ный каталог писем и индекс FTS5 через Microsoft.Data.Sqlite.</td></tr>
<tr><td align="left" valign="top" width="33%">Git</td><td align="left" valign="top" width="67%">Хране&shy;ние исход&shy;ников, тегов и истории выпусков.</td></tr>
<tr><td align="left" valign="top" width="33%">GitHub</td><td align="left" valign="top" width="67%">Публи&shy;кация ZIP в Releases и про&shy;верки через GitHub Actions.</td></tr>
</tbody>
</table>

</details>

<p align="right"><a href="#sections">↑ К разделам</a></p>

---

<a id="data"></a>
<a id="database"></a>
<a id="-данные-и-связи"></a>

## 💾 Данные и хранение

Каталог SQLite связывает письма и вложения с оригиналами сообщений. Файлы ящиков и резервные копии хранятся отдельно от программы.

<a id="security"></a>

<a id="-защита-и-сохранность"></a>

### Защита и сохранность
Переписка хранится локально. Переносимый формат пароля является кодированием, а не шифрованием. В «Клиент → Безопасность» можно защитить пароли Windows DPAPI; после переноса на другой компьютер их потребуется ввести заново. Это не шифрует письма и базу. Старые резервные копии сохраняют прежний формат секретов.

HTML блокирует сценарии, формы, фреймы, локальные файлы и внешние CSS. Внешние картинки загружаются по HTTP/HTTPS и могут сообщить отправителю о просмотре. Локальное прочтение, перемещение и корзина не меняют сервер; отдельная очистка IMAP требует подтверждения.

[Авторство и источники](docs/ASSET_SOURCES.md) · [NOTICE](NOTICE) · [Работа с копиями](docs/OPERATIONS.md).


<p align="center"><a href="docs/assets/er.svg"><picture><source media="(max-width:600px)" srcset="docs/assets/mobile/er.svg"><img src="docs/assets/er.svg" width="1000" alt="Основные физические и логические связи SQLite; полный состав в каталоге"></picture></a></p>

Общий каталог содержит 18 таблиц SQLite: 13 обычных, одну виртуальную FTS5 и четыре внутренних таблицы индекса. Файл ящика содержит отдельную схему с BLOB-оригиналами. Обзор выше показывает основные связи, а не всю базу.

<table width="100%"><thead><tr><th width="330" align="left">Данные</th><th width="670" align="left">Расположение и назначение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="33%">Общий архив</td><td align="left" valign="top" width="67%"><code>Данные/Архив/archive.sqlite</code>: настройки, письма, черно&shy;вики, метки и индекс.</td></tr>
<tr><td align="left" valign="top" width="33%">Ориги&shy;налы</td><td align="left" valign="top" width="67%"><code>objects/</code>: MIME/MSG; вложе&shy;ния хра&shy;нятся внутри оригиналов.</td></tr>
<tr><td align="left" valign="top" width="33%">Файлы ящиков</td><td align="left" valign="top" width="67%"><code>Ящики/mailbox-ID.sqlite</code>: поис&shy;ковые записи и ориги&shy;налы BLOB, без пароля подключения.</td></tr>
<tr><td align="left" valign="top" width="33%">Рабочие файлы</td><td align="left" valign="top" width="67%"><code>staging/</code>, <code>view.json</code>, <code>operations.log</code>.</td></tr>
<tr><td align="left" valign="top" width="33%">Резерв&shy;ные снимки</td><td align="left" valign="top" width="67%"><code>Данные/Резервные копии/</code>: весь архив и журналы очистки.</td></tr>
</tbody></table>

[Полный каталог таблиц и столбцов](docs/DATABASE.md) · [Общая SQL-схема](docs/schema/main.sql) · [Схема файла ящика](docs/schema/mailbox.sql). Физические FK и логические ссылки различены. Для переноса нужен весь архив, а не одна база.

<p align="right"><a href="#sections">↑ К разделам</a></p>

---

<a id="history"></a>
<a id="-история-изменений"></a>

## 🕘 История изменений

По версии выпуска можно найти изменения в импорте, поиске, отправке и резервном копировании писем.

<table width="100%"><thead><tr><th width="250" align="left">Версия</th><th width="250" align="left">Дата</th><th width="500" align="left">Изменения</th></tr></thead><tbody>
<tr><td align="right" valign="top" width="25%">2.3.1</td><td align="right" valign="top" width="25%">19.11.2026</td><td align="left" valign="top" width="50%">При скачивании с очисткой одного или всех IMAP-ящиков программа проверяет локальные оригиналы. Полная копия всех ящиков создаётся только кнопкой «Резервная копия» и сохраняется в <code>Данные/Резервные копии</code>.</td></tr>
<tr><td align="right" valign="top" width="25%">2.3.0</td><td align="right" valign="top" width="25%">15.11.2026</td><td align="left" valign="top" width="50%">HTML-кар&shy;тинки и стили, входя&shy;щие всех ящиков, счёт&shy;чики непро&shy;читан&shy;ных и исправ&shy;ления списка / импорта.</td></tr>
<tr><td align="right" valign="top" width="25%">2.2.0</td><td align="left" valign="top" width="25%">Не зафик&shy;сиро&shy;вана</td><td align="left" valign="top" width="50%">После&shy;дова&shy;тельное скачи&shy;вание и прове&shy;ренная очистка всех IMAP-ящиков.</td></tr>
<tr><td align="right" valign="top" width="25%">2.1.0</td><td align="left" valign="top" width="25%">Не зафик&shy;сиро&shy;вана</td><td align="left" valign="top" width="50%">Единые заго&shy;ловки, значок и улуч&shy;шения редакторов.</td></tr>
<tr><td align="left" valign="top" width="25%">2.0.1 / 2.0</td><td align="left" valign="top" width="25%">Не зафик&shy;сиро&shy;вана</td><td align="left" valign="top" width="50%">Прочте&shy;ние, мини-клиент, отправка, кон&shy;такты, правила и аналитика.</td></tr>
</tbody></table>

[Полная сохранённая история функций и редакций документации](docs/CHANGELOG.md).

<p align="right"><a href="#sections">↑ К разделам</a></p>

---

<a id="docs"></a>

## 📚 Документация

Выберите руководство для работы с приложением, сборки из исходников или сопровождения.

[Оглавление руководств](docs/INDEX.md)

<p align="right"><a href="#sections">↑ К разделам</a></p>

<!-- wdsr-attribution:start -->


<hr>

<p align="center">
  <strong><a href="https://wdsr.ru/">Создание сайтов WDSR.RU</a></strong><br>
  © 2026 Общество с ограниченной ответственностью «Веб Девелопмент Систем Рус»<br>
  <strong>ИНН</strong> 5043091883 &nbsp;·&nbsp; <strong>КПП</strong> 504301001 &nbsp;·&nbsp; <strong>ОГРН</strong> 1255000092995
</p>

<p align="center">
  Разработчик<br>
  <strong>Пыников Дмитрий Дмитриевич</strong> &nbsp;·&nbsp; <a href="https://t.me/pynikovdd">@pynikovdd</a>
</p>

<p align="center">
  <a href="https://vk.com/pynikovdd"><img src="docs/assets/wdsr/vk.svg" width="112" height="32" alt="ВКонтакте — @pynikovdd"></a>
  <a href="https://dzen.ru/pynikovdd"><img src="docs/assets/wdsr/dzen.svg" width="112" height="32" alt="Дзен — @pynikovdd"></a>
  <a href="https://t.me/pynikovdd"><img src="docs/assets/wdsr/telegram.svg" width="112" height="32" alt="Telegram — @pynikovdd"></a>
  <a href="https://max.ru/pynikovdd"><img src="docs/assets/wdsr/max.svg" width="112" height="32" alt="MAX — @pynikovdd"></a>
  <a href="https://x.com/pynikovdd"><img src="docs/assets/wdsr/x.svg" width="112" height="32" alt="X — @pynikovdd"></a>
  <a href="https://www.youtube.com/@pynikovdd"><img src="docs/assets/wdsr/youtube.svg" width="112" height="32" alt="YouTube — @pynikovdd"></a>
  <a href="https://rutube.ru/u/pynikovdd/"><img src="docs/assets/wdsr/rutube.svg" width="112" height="32" alt="RUTUBE — @pynikovdd"></a>
</p>

<p align="center"><a href="NOTICE">Сведения о правообладателе</a></p>


<!-- wdsr-attribution:end -->
