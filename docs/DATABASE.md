# Локальные базы и форматы данных

[Индекс](INDEX.md) · [Архитектура](ARCHITECTURE.md)

Общая база — `Данные/Архив/archive.sqlite`. Версия схемы `PRAGMA user_version=5`. Файлы `Ящики/mailbox-ID.sqlite` — зеркала отдельного ящика со схемой `mirror_meta.schema=5`. Общая база содержит настройки и записи, зеркала — поисковые данные и оригиналы BLOB; поле `accounts.secret` в зеркале пустое. Одно зеркало не заменяет полный архив и настройки SMTP.

## Общая база

18 таблиц SQLite: 13 обычных, 1 виртуальная FTS5 и 4 внутренних таблицы FTS5. [Полная пустая схема](schema/main.sql).

<table width="100%"><thead><tr><th align="left" width="330">Таблица</th><th align="left" width="100">Столбцов</th><th align="left" width="570">Назначение</th></tr></thead><tbody>
<tr><td><code>account_revisions</code></td><td>2</td><td>Версии изменений для проверки актуальности зеркал</td></tr>
<tr><td><code>accounts</code></td><td>8</td><td>Настройки подключения и учётные данные в общей базе</td></tr>
<tr><td><code>client_preferences</code></td><td>2</td><td>Настройки клиента и политика защиты паролей</td></tr>
<tr><td><code>contacts</code></td><td>5</td><td>Общий и отдельные справочники контактов</td></tr>
<tr><td><code>drafts</code></td><td>11</td><td>Черновики и состояния отправки</td></tr>
<tr><td><code>folders</code></td><td>7</td><td>Папки сервера и локальные папки; display_name не меняет серверный путь</td></tr>
<tr><td><code>mail_fts</code></td><td>4</td><td>Виртуальный полнотекстовый индекс писем</td></tr>
<tr><td><code>mail_fts_config</code></td><td>2</td><td>Внутренняя таблица индекса FTS5; обслуживается SQLite</td></tr>
<tr><td><code>mail_fts_data</code></td><td>2</td><td>Внутренняя таблица индекса FTS5; обслуживается SQLite</td></tr>
<tr><td><code>mail_fts_docsize</code></td><td>2</td><td>Внутренняя таблица индекса FTS5; обслуживается SQLite</td></tr>
<tr><td><code>mail_fts_idx</code></td><td>3</td><td>Внутренняя таблица индекса FTS5; обслуживается SQLite</td></tr>
<tr><td><code>mail_rules</code></td><td>6</td><td>Правила локального перемещения</td></tr>
<tr><td><code>message_locations</code></td><td>3</td><td>Текущее локальное размещение; исходная папка сообщения сохраняется</td></tr>
<tr><td><code>message_marks</code></td><td>4</td><td>Избранное, теги и цвет</td></tr>
<tr><td><code>message_states</code></td><td>2</td><td>Локальный статус прочтения</td></tr>
<tr><td><code>messages</code></td><td>12</td><td>Поисковый каталог и путь исходного письма</td></tr>
<tr><td><code>sender_settings</code></td><td>9</td><td>SMTP, адрес отправителя и подпись</td></tr>
<tr><td><code>source_files</code></td><td>3</td><td>Соответствие исходного MSG/MIME ключу импорта</td></tr>
</tbody></table>
<details>
<summary><strong>account_revisions · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>account_id</code></td><td>INTEGER</td><td>PK</td></tr>
<tr><td><code>revision</code></td><td>INTEGER · NOT NULL</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>accounts · 8 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>id</code></td><td>INTEGER</td><td>PK</td></tr>
<tr><td><code>name</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>protocol</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>host</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>port</code></td><td>INTEGER · NOT NULL</td><td></td></tr>
<tr><td><code>security</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>login</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>secret</code></td><td>TEXT · NOT NULL</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>client_preferences · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>key</code></td><td>TEXT</td><td>PK</td></tr>
<tr><td><code>value</code></td><td>TEXT · NOT NULL</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>contacts · 5 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>id</code></td><td>INTEGER</td><td>PK</td></tr>
<tr><td><code>account_id</code></td><td>INTEGER</td><td></td></tr>
<tr><td><code>name</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>email</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>notes</code></td><td>TEXT · NOT NULL</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>drafts · 11 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>id</code></td><td>INTEGER</td><td>PK</td></tr>
<tr><td><code>account_id</code></td><td>INTEGER · NOT NULL</td><td></td></tr>
<tr><td><code>recipients</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>cc</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>bcc</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>subject</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>body</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>attachments</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>status</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>updated</code></td><td>INTEGER · NOT NULL</td><td></td></tr>
<tr><td><code>include_signature</code></td><td>INTEGER · NOT NULL</td><td> · 1</td></tr>
</tbody></table>

</details>
<details>
<summary><strong>folders · 7 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>id</code></td><td>INTEGER</td><td>PK</td></tr>
<tr><td><code>account_id</code></td><td>INTEGER · NOT NULL</td><td></td></tr>
<tr><td><code>path</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>separator</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>display_name</code></td><td>TEXT · NOT NULL</td><td> · &#x27;&#x27;</td></tr>
<tr><td><code>is_local</code></td><td>INTEGER · NOT NULL</td><td> · 0</td></tr>
<tr><td><code>hidden</code></td><td>INTEGER · NOT NULL</td><td> · 0</td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts · 4 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>subject</code></td><td>SQLite dynamic</td><td></td></tr>
<tr><td><code>sender</code></td><td>SQLite dynamic</td><td></td></tr>
<tr><td><code>recipients</code></td><td>SQLite dynamic</td><td></td></tr>
<tr><td><code>body</code></td><td>SQLite dynamic</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_config · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>k</code></td><td>SQLite dynamic · NOT NULL</td><td>PK</td></tr>
<tr><td><code>v</code></td><td>SQLite dynamic</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_data · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>id</code></td><td>INTEGER</td><td>PK</td></tr>
<tr><td><code>block</code></td><td>BLOB</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_docsize · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>id</code></td><td>INTEGER</td><td>PK</td></tr>
<tr><td><code>sz</code></td><td>BLOB</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_idx · 3 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>segid</code></td><td>SQLite dynamic · NOT NULL</td><td>PK</td></tr>
<tr><td><code>term</code></td><td>SQLite dynamic · NOT NULL</td><td>PK</td></tr>
<tr><td><code>pgno</code></td><td>SQLite dynamic</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_rules · 6 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>id</code></td><td>INTEGER</td><td>PK</td></tr>
<tr><td><code>account_id</code></td><td>INTEGER · NOT NULL</td><td></td></tr>
<tr><td><code>kind</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>needle</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>folder_id</code></td><td>INTEGER · NOT NULL</td><td></td></tr>
<tr><td><code>enabled</code></td><td>INTEGER · NOT NULL</td><td> · 1</td></tr>
</tbody></table>

</details>
<details>
<summary><strong>message_locations · 3 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>message_id</code></td><td>INTEGER</td><td>PK</td></tr>
<tr><td><code>folder_id</code></td><td>INTEGER · NOT NULL</td><td></td></tr>
<tr><td><code>previous_folder_id</code></td><td>INTEGER</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>message_marks · 4 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>message_id</code></td><td>INTEGER</td><td>PK</td></tr>
<tr><td><code>favorite</code></td><td>INTEGER · NOT NULL</td><td> · 0</td></tr>
<tr><td><code>tags</code></td><td>TEXT · NOT NULL</td><td> · &#x27;&#x27;</td></tr>
<tr><td><code>color</code></td><td>TEXT · NOT NULL</td><td> · &#x27;&#x27;</td></tr>
</tbody></table>

</details>
<details>
<summary><strong>message_states · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>message_id</code></td><td>INTEGER</td><td>PK</td></tr>
<tr><td><code>is_read</code></td><td>INTEGER · NOT NULL</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>messages · 12 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>id</code></td><td>INTEGER</td><td>PK</td></tr>
<tr><td><code>account_id</code></td><td>INTEGER · NOT NULL</td><td></td></tr>
<tr><td><code>folder_id</code></td><td>INTEGER · NOT NULL</td><td></td></tr>
<tr><td><code>source_key</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>sender</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>recipients</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>subject</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>date</code></td><td>INTEGER · NOT NULL</td><td></td></tr>
<tr><td><code>body</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>raw_path</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>attachments</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>has_attachments</code></td><td>INTEGER · NOT NULL</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>sender_settings · 9 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>account_id</code></td><td>INTEGER</td><td>PK</td></tr>
<tr><td><code>display_name</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>from_address</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>smtp_host</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>smtp_port</code></td><td>INTEGER · NOT NULL</td><td></td></tr>
<tr><td><code>smtp_security</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>smtp_login</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>smtp_secret</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>signature</code></td><td>TEXT · NOT NULL</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>source_files · 3 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>folder_id</code></td><td>INTEGER · NOT NULL</td><td>PK</td></tr>
<tr><td><code>source_key</code></td><td>TEXT · NOT NULL</td><td>PK</td></tr>
<tr><td><code>raw_path</code></td><td>TEXT · NOT NULL</td><td></td></tr>
</tbody></table>

</details>
## Файл отдельного ящика

14 таблиц SQLite: 9 обычных, 1 виртуальная FTS5 и 4 внутренних таблицы FTS5. [Полная пустая схема](schema/mailbox.sql).

<table width="100%"><thead><tr><th align="left" width="330">Таблица</th><th align="left" width="100">Столбцов</th><th align="left" width="570">Назначение</th></tr></thead><tbody>
<tr><td><code>accounts</code></td><td>8</td><td>Настройки подключения и учётные данные в общей базе</td></tr>
<tr><td><code>folders</code></td><td>7</td><td>Папки сервера и локальные папки; display_name не меняет серверный путь</td></tr>
<tr><td><code>mail_fts</code></td><td>4</td><td>Виртуальный полнотекстовый индекс писем</td></tr>
<tr><td><code>mail_fts_config</code></td><td>2</td><td>Внутренняя таблица индекса FTS5; обслуживается SQLite</td></tr>
<tr><td><code>mail_fts_data</code></td><td>2</td><td>Внутренняя таблица индекса FTS5; обслуживается SQLite</td></tr>
<tr><td><code>mail_fts_docsize</code></td><td>2</td><td>Внутренняя таблица индекса FTS5; обслуживается SQLite</td></tr>
<tr><td><code>mail_fts_idx</code></td><td>3</td><td>Внутренняя таблица индекса FTS5; обслуживается SQLite</td></tr>
<tr><td><code>message_locations</code></td><td>3</td><td>Текущее локальное размещение; исходная папка сообщения сохраняется</td></tr>
<tr><td><code>message_marks</code></td><td>4</td><td>Избранное, теги и цвет</td></tr>
<tr><td><code>message_states</code></td><td>2</td><td>Локальный статус прочтения</td></tr>
<tr><td><code>messages</code></td><td>12</td><td>Поисковый каталог и путь исходного письма</td></tr>
<tr><td><code>mirror_meta</code></td><td>2</td><td>Версия и актуальность файла отдельного ящика</td></tr>
<tr><td><code>originals</code></td><td>3</td><td>MIME/MSG-оригиналы в BLOB без пароля подключения</td></tr>
<tr><td><code>source_files</code></td><td>3</td><td>Соответствие исходного MSG/MIME ключу импорта</td></tr>
</tbody></table>
<details>
<summary><strong>accounts · 8 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>id</code></td><td>INTEGER</td><td>PK</td></tr>
<tr><td><code>name</code></td><td>TEXT</td><td></td></tr>
<tr><td><code>protocol</code></td><td>TEXT</td><td></td></tr>
<tr><td><code>host</code></td><td>TEXT</td><td></td></tr>
<tr><td><code>port</code></td><td>INTEGER</td><td></td></tr>
<tr><td><code>security</code></td><td>TEXT</td><td></td></tr>
<tr><td><code>login</code></td><td>TEXT</td><td></td></tr>
<tr><td><code>secret</code></td><td>TEXT</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>folders · 7 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>id</code></td><td>INTEGER</td><td>PK</td></tr>
<tr><td><code>account_id</code></td><td>INTEGER</td><td></td></tr>
<tr><td><code>path</code></td><td>TEXT</td><td></td></tr>
<tr><td><code>separator</code></td><td>TEXT</td><td></td></tr>
<tr><td><code>display_name</code></td><td>TEXT</td><td></td></tr>
<tr><td><code>is_local</code></td><td>INTEGER</td><td> · 0</td></tr>
<tr><td><code>hidden</code></td><td>INTEGER</td><td> · 0</td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts · 4 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>subject</code></td><td>SQLite dynamic</td><td></td></tr>
<tr><td><code>sender</code></td><td>SQLite dynamic</td><td></td></tr>
<tr><td><code>recipients</code></td><td>SQLite dynamic</td><td></td></tr>
<tr><td><code>body</code></td><td>SQLite dynamic</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_config · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>k</code></td><td>SQLite dynamic · NOT NULL</td><td>PK</td></tr>
<tr><td><code>v</code></td><td>SQLite dynamic</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_data · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>id</code></td><td>INTEGER</td><td>PK</td></tr>
<tr><td><code>block</code></td><td>BLOB</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_docsize · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>id</code></td><td>INTEGER</td><td>PK</td></tr>
<tr><td><code>sz</code></td><td>BLOB</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_idx · 3 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>segid</code></td><td>SQLite dynamic · NOT NULL</td><td>PK</td></tr>
<tr><td><code>term</code></td><td>SQLite dynamic · NOT NULL</td><td>PK</td></tr>
<tr><td><code>pgno</code></td><td>SQLite dynamic</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>message_locations · 3 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>message_id</code></td><td>INTEGER</td><td>PK</td></tr>
<tr><td><code>folder_id</code></td><td>INTEGER</td><td></td></tr>
<tr><td><code>previous_folder_id</code></td><td>INTEGER</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>message_marks · 4 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>message_id</code></td><td>INTEGER</td><td>PK</td></tr>
<tr><td><code>favorite</code></td><td>INTEGER · NOT NULL</td><td> · 0</td></tr>
<tr><td><code>tags</code></td><td>TEXT · NOT NULL</td><td> · &#x27;&#x27;</td></tr>
<tr><td><code>color</code></td><td>TEXT · NOT NULL</td><td> · &#x27;&#x27;</td></tr>
</tbody></table>

</details>
<details>
<summary><strong>message_states · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>message_id</code></td><td>INTEGER</td><td>PK</td></tr>
<tr><td><code>is_read</code></td><td>INTEGER · NOT NULL</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>messages · 12 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>id</code></td><td>INTEGER</td><td>PK</td></tr>
<tr><td><code>account_id</code></td><td>INTEGER</td><td></td></tr>
<tr><td><code>folder_id</code></td><td>INTEGER</td><td></td></tr>
<tr><td><code>source_key</code></td><td>TEXT</td><td></td></tr>
<tr><td><code>sender</code></td><td>TEXT</td><td></td></tr>
<tr><td><code>recipients</code></td><td>TEXT</td><td></td></tr>
<tr><td><code>subject</code></td><td>TEXT</td><td></td></tr>
<tr><td><code>date</code></td><td>INTEGER</td><td></td></tr>
<tr><td><code>body</code></td><td>TEXT</td><td></td></tr>
<tr><td><code>raw_path</code></td><td>TEXT</td><td></td></tr>
<tr><td><code>attachments</code></td><td>TEXT</td><td></td></tr>
<tr><td><code>has_attachments</code></td><td>INTEGER</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mirror_meta · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>key</code></td><td>TEXT</td><td>PK</td></tr>
<tr><td><code>value</code></td><td>TEXT</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>originals · 3 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>path</code></td><td>TEXT</td><td>PK</td></tr>
<tr><td><code>sha256</code></td><td>TEXT · NOT NULL</td><td></td></tr>
<tr><td><code>content</code></td><td>BLOB · NOT NULL</td><td></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>source_files · 3 столбцов</strong></summary>

<table width="100%"><thead><tr><th align="left" width="250">Столбец</th><th align="left" width="450">Тип / обязательность</th><th align="left" width="300">Ключ / значение по умолчанию</th></tr></thead><tbody>
<tr><td><code>folder_id</code></td><td>INTEGER</td><td></td></tr>
<tr><td><code>source_key</code></td><td>TEXT</td><td></td></tr>
<tr><td><code>raw_path</code></td><td>TEXT</td><td></td></tr>
</tbody></table>

</details>

## Связи и оригиналы

В общей базе внешние ключи объявлены для принадлежности папок и сообщений, состояний, меток, правил, контактов и настроек отправителя. `previous_folder_id` — логическая ссылка без FK; сопоставление `raw_path` и файла `objects/<hash>.*` также выполняется приложением. В зеркалах FK не объявлены: состав копируется и проверяется кодом `MailboxFiles`.

`mail_fts.rowid` логически соответствует `messages.id`; триггеры обновляют полнотекстовый индекс. Четыре shadow-таблицы FTS5 не являются отдельными пользовательскими модулями. [Все столбцы и физические FK в JSON](DATABASE_SCHEMA.json).

## Файлы вне базы

- `objects/` — MIME EML и сохранённые MSG с именем SHA-256; вложения остаются внутри оригинала.
- `staging/` — рабочие файлы импорта, включая копию PST; прерванная операция может оставить временные файлы.
- `view.json` — режим просмотра и выбранный ящик; `operations.log` — диагностический журнал.
- `Данные/Резервные копии/<дата-время-идентификатор>/Архив/` — база и оригиналы всего архива перед очисткой IMAP. Рядом сохраняются план и журнал операции. Копии могут содержать старые форматы паролей. Автоматического срока хранения нет.

Полная переносимая копия включает всю папку `Данные/Архив` при закрытой программе. Ни SQL-экспорт схемы, ни одна `archive.sqlite` без `objects` не являются полной копией почты. Порядок восстановления: [OPERATIONS.md](OPERATIONS.md).
