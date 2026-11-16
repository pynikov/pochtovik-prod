# Локальные базы и форматы данных

[Индекс](INDEX.md) · [Архитектура](ARCHITECTURE.md)

Общая база — `Данные/Архив/archive.sqlite`. Версия схемы `PRAGMA user_version=5`. Файлы `Ящики/mailbox-ID.sqlite` — зеркала отдельного ящика со схемой `mirror_meta.schema=5`. Общая база содержит настройки и записи, зеркала — поисковые данные и оригиналы BLOB; поле `accounts.secret` в зеркале пустое. Одно зеркало не заменяет полный архив и настройки SMTP.

## Общая база

18 таблиц SQLite: 13 обычных, 1 виртуальная FTS5 и 4 внутренних таблицы FTS5. [Полная пустая схема](schema/main.sql).

<table width="100%"><thead><tr><th width="250" align="left">Таблица</th><th width="250" align="left">Столбцов</th><th width="500" align="left">Назначение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>account_revisions</code></td><td align="right" valign="top" width="25%">2</td><td align="left" valign="top" width="50%">Версии изме&shy;нений для про&shy;верки акту&shy;ально&shy;сти зеркал</td></tr>
<tr><td align="left" valign="top" width="25%"><code>accounts</code></td><td align="right" valign="top" width="25%">8</td><td align="left" valign="top" width="50%">Настройки подклю&shy;чения и учётные данные в общей базе</td></tr>
<tr><td align="left" valign="top" width="25%"><code>client_preferences</code></td><td align="right" valign="top" width="25%">2</td><td align="left" valign="top" width="50%">Настройки клиента и поли&shy;тика защиты паролей</td></tr>
<tr><td align="left" valign="top" width="25%"><code>contacts</code></td><td align="right" valign="top" width="25%">5</td><td align="left" valign="top" width="50%">Общий и отдель&shy;ные спра&shy;вочники контак&shy;тов</td></tr>
<tr><td align="left" valign="top" width="25%"><code>drafts</code></td><td align="right" valign="top" width="25%">11</td><td align="left" valign="top" width="50%">Черно&shy;вики и состо&shy;яния отправки</td></tr>
<tr><td align="left" valign="top" width="25%"><code>folders</code></td><td align="right" valign="top" width="25%">7</td><td align="left" valign="top" width="50%">Папки сервера и локаль&shy;ные папки; display_name не меняет сервер&shy;ный путь</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mail_fts</code></td><td align="right" valign="top" width="25%">4</td><td align="left" valign="top" width="50%">Вирту&shy;альный полно&shy;тексто&shy;вый индекс писем</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mail_fts_config</code></td><td align="right" valign="top" width="25%">2</td><td align="left" valign="top" width="50%">Вну&shy;тренняя таблица индекса FTS5; обслу&shy;жива&shy;ется SQLite</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mail_fts_data</code></td><td align="right" valign="top" width="25%">2</td><td align="left" valign="top" width="50%">Вну&shy;тренняя таблица индекса FTS5; обслу&shy;жива&shy;ется SQLite</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mail_fts_docsize</code></td><td align="right" valign="top" width="25%">2</td><td align="left" valign="top" width="50%">Вну&shy;тренняя таблица индекса FTS5; обслу&shy;жива&shy;ется SQLite</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mail_fts_idx</code></td><td align="right" valign="top" width="25%">3</td><td align="left" valign="top" width="50%">Вну&shy;тренняя таблица индекса FTS5; обслу&shy;жива&shy;ется SQLite</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mail_rules</code></td><td align="right" valign="top" width="25%">6</td><td align="left" valign="top" width="50%">Правила локаль&shy;ного пере&shy;мещения</td></tr>
<tr><td align="left" valign="top" width="25%"><code>message_locations</code></td><td align="right" valign="top" width="25%">3</td><td align="left" valign="top" width="50%">Текущее локаль&shy;ное разме&shy;щение; исход&shy;ная папка сооб&shy;щения сохра&shy;няется</td></tr>
<tr><td align="left" valign="top" width="25%"><code>message_marks</code></td><td align="right" valign="top" width="25%">4</td><td align="left" valign="top" width="50%">Избран&shy;ное, теги и цвет</td></tr>
<tr><td align="left" valign="top" width="25%"><code>message_states</code></td><td align="right" valign="top" width="25%">2</td><td align="left" valign="top" width="50%">Локаль&shy;ный статус прочте&shy;ния</td></tr>
<tr><td align="left" valign="top" width="25%"><code>messages</code></td><td align="right" valign="top" width="25%">12</td><td align="left" valign="top" width="50%">Поис&shy;ковый каталог и путь исход&shy;ного письма</td></tr>
<tr><td align="left" valign="top" width="25%"><code>sender_settings</code></td><td align="right" valign="top" width="25%">9</td><td align="left" valign="top" width="50%">SMTP, адрес отпра&shy;вителя и подпись</td></tr>
<tr><td align="left" valign="top" width="25%"><code>source_files</code></td><td align="right" valign="top" width="25%">3</td><td align="left" valign="top" width="50%">Соот&shy;вет&shy;ствие исход&shy;ного MSG/MIME ключу импорта</td></tr>
</tbody></table>
<details>
<summary><strong>account_revisions · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>account_id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>revision</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>accounts · 8 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>name</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>protocol</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>host</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>port</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>security</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>login</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>secret</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>client_preferences · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>key</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>value</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>contacts · 5 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>account_id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>name</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>email</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>notes</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>drafts · 11 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>account_id</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>recipients</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>cc</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>bcc</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>subject</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>body</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>attachments</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>status</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>updated</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>include_signature</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"> · 1</td></tr>
</tbody></table>

</details>
<details>
<summary><strong>folders · 7 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>account_id</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>path</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>separator</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>display_name</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"> · &#x27;&#x27;</td></tr>
<tr><td align="left" valign="top" width="25%"><code>is_local</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"> · 0</td></tr>
<tr><td align="left" valign="top" width="25%"><code>hidden</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"> · 0</td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts · 4 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>subject</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>sender</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>recipients</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>body</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_config · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>k</code></td><td align="left" valign="top" width="25%">SQLite dynamic · NOT NULL</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>v</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_data · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>block</code></td><td align="left" valign="top" width="25%">BLOB</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_docsize · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>sz</code></td><td align="left" valign="top" width="25%">BLOB</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_idx · 3 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>segid</code></td><td align="left" valign="top" width="25%">SQLite dynamic · NOT NULL</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>term</code></td><td align="left" valign="top" width="25%">SQLite dynamic · NOT NULL</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>pgno</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_rules · 6 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>account_id</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>kind</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>needle</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>folder_id</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>enabled</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"> · 1</td></tr>
</tbody></table>

</details>
<details>
<summary><strong>message_locations · 3 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>message_id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>folder_id</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>previous_folder_id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>message_marks · 4 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>message_id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>favorite</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"> · 0</td></tr>
<tr><td align="left" valign="top" width="25%"><code>tags</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"> · &#x27;&#x27;</td></tr>
<tr><td align="left" valign="top" width="25%"><code>color</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"> · &#x27;&#x27;</td></tr>
</tbody></table>

</details>
<details>
<summary><strong>message_states · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>message_id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>is_read</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>messages · 12 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>account_id</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>folder_id</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>source_key</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>sender</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>recipients</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>subject</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>date</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>body</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>raw_path</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>attachments</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>has_attachments</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>sender_settings · 9 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>account_id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>display_name</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>from_address</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>smtp_host</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>smtp_port</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>smtp_security</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>smtp_login</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>smtp_secret</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>signature</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>source_files · 3 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>folder_id</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>source_key</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>raw_path</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
## Файл отдельного ящика

14 таблиц SQLite: 9 обычных, 1 виртуальная FTS5 и 4 внутренних таблицы FTS5. [Полная пустая схема](schema/mailbox.sql).

<table width="100%"><thead><tr><th width="250" align="left">Таблица</th><th width="250" align="left">Столбцов</th><th width="500" align="left">Назначение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>accounts</code></td><td align="right" valign="top" width="25%">8</td><td align="left" valign="top" width="50%">Настройки подклю&shy;чения и учётные данные в общей базе</td></tr>
<tr><td align="left" valign="top" width="25%"><code>folders</code></td><td align="right" valign="top" width="25%">7</td><td align="left" valign="top" width="50%">Папки сервера и локаль&shy;ные папки; display_name не меняет сервер&shy;ный путь</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mail_fts</code></td><td align="right" valign="top" width="25%">4</td><td align="left" valign="top" width="50%">Вирту&shy;альный полно&shy;тексто&shy;вый индекс писем</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mail_fts_config</code></td><td align="right" valign="top" width="25%">2</td><td align="left" valign="top" width="50%">Вну&shy;тренняя таблица индекса FTS5; обслу&shy;жива&shy;ется SQLite</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mail_fts_data</code></td><td align="right" valign="top" width="25%">2</td><td align="left" valign="top" width="50%">Вну&shy;тренняя таблица индекса FTS5; обслу&shy;жива&shy;ется SQLite</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mail_fts_docsize</code></td><td align="right" valign="top" width="25%">2</td><td align="left" valign="top" width="50%">Вну&shy;тренняя таблица индекса FTS5; обслу&shy;жива&shy;ется SQLite</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mail_fts_idx</code></td><td align="right" valign="top" width="25%">3</td><td align="left" valign="top" width="50%">Вну&shy;тренняя таблица индекса FTS5; обслу&shy;жива&shy;ется SQLite</td></tr>
<tr><td align="left" valign="top" width="25%"><code>message_locations</code></td><td align="right" valign="top" width="25%">3</td><td align="left" valign="top" width="50%">Текущее локаль&shy;ное разме&shy;щение; исход&shy;ная папка сооб&shy;щения сохра&shy;няется</td></tr>
<tr><td align="left" valign="top" width="25%"><code>message_marks</code></td><td align="right" valign="top" width="25%">4</td><td align="left" valign="top" width="50%">Избран&shy;ное, теги и цвет</td></tr>
<tr><td align="left" valign="top" width="25%"><code>message_states</code></td><td align="right" valign="top" width="25%">2</td><td align="left" valign="top" width="50%">Локаль&shy;ный статус прочте&shy;ния</td></tr>
<tr><td align="left" valign="top" width="25%"><code>messages</code></td><td align="right" valign="top" width="25%">12</td><td align="left" valign="top" width="50%">Поис&shy;ковый каталог и путь исход&shy;ного письма</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mirror_meta</code></td><td align="right" valign="top" width="25%">2</td><td align="left" valign="top" width="50%">Версия и акту&shy;аль&shy;ность файла отдель&shy;ного ящика</td></tr>
<tr><td align="left" valign="top" width="25%"><code>originals</code></td><td align="right" valign="top" width="25%">3</td><td align="left" valign="top" width="50%">MIME/MSG-ориги&shy;налы в BLOB без пароля подклю&shy;чения</td></tr>
<tr><td align="left" valign="top" width="25%"><code>source_files</code></td><td align="right" valign="top" width="25%">3</td><td align="left" valign="top" width="50%">Соот&shy;вет&shy;ствие исход&shy;ного MSG/MIME ключу импорта</td></tr>
</tbody></table>
<details>
<summary><strong>accounts · 8 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>name</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>protocol</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>host</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>port</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>security</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>login</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>secret</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>folders · 7 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>account_id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>path</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>separator</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>display_name</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>is_local</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"> · 0</td></tr>
<tr><td align="left" valign="top" width="25%"><code>hidden</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"> · 0</td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts · 4 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>subject</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>sender</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>recipients</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>body</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_config · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>k</code></td><td align="left" valign="top" width="25%">SQLite dynamic · NOT NULL</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>v</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_data · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>block</code></td><td align="left" valign="top" width="25%">BLOB</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_docsize · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>sz</code></td><td align="left" valign="top" width="25%">BLOB</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_idx · 3 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>segid</code></td><td align="left" valign="top" width="25%">SQLite dynamic · NOT NULL</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>term</code></td><td align="left" valign="top" width="25%">SQLite dynamic · NOT NULL</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>pgno</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>message_locations · 3 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>message_id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>folder_id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>previous_folder_id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>message_marks · 4 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>message_id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>favorite</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"> · 0</td></tr>
<tr><td align="left" valign="top" width="25%"><code>tags</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"> · &#x27;&#x27;</td></tr>
<tr><td align="left" valign="top" width="25%"><code>color</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"> · &#x27;&#x27;</td></tr>
</tbody></table>

</details>
<details>
<summary><strong>message_states · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>message_id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>is_read</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>messages · 12 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>account_id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>folder_id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>source_key</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>sender</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>recipients</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>subject</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>date</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>body</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>raw_path</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>attachments</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>has_attachments</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mirror_meta · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>key</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>value</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>originals · 3 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>path</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>sha256</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>content</code></td><td align="left" valign="top" width="25%">BLOB · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>source_files · 3 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Поле</th><th width="250" align="left">Тип</th><th width="500" align="left">Ключ / значение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>folder_id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>source_key</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>raw_path</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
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
