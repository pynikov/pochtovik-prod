"""Generate repository documentation from Git paths, without reading runtime mail."""
from pathlib import Path, PurePosixPath
import hashlib, json, subprocess, sys, html

ROOT=Path(__file__).resolve().parents[1]
PURPOSE={
'INSTALL.md':'Установка переносимого клиента Windows, проверка запуска и обновление',
'windows.yml':'CI сборки Windows и изолированных почтовых сценариев',
'check_publication.py':'Проверка секретов в Git и публикуемых файлах',
'publication.yml':'CI проверки секретов с проверенной версией Gitleaks',
'TESTING.md':'Среды, команды, результаты и границы воспроизводимых проверок',
'.editorconfig':'Единые кодировка, окончания строк и пробелы',
'.gitattributes':'Правила Git для текстовых и бинарных файлов',
'AllMailboxCleanup.cs':'Последовательная загрузка и проверенная очистка всех IMAP-ящиков',
'AllMailboxMain.cs':'Кнопка и интерфейс общей очистки ящиков',
'AnalyticsForm.cs':'Аналитическая панель, периодизация, график и CSV',
'AppBrand.cs':'Значок продукта и единые заголовки окон',
'ArchiveDialogs.cs':'Диалоги сохранения, подтверждения и выбора файлов',
'ArchiveStore.cs':'Общая SQLite-база, MIME-оригиналы, полнотекстовый поиск и папки',
'ArchiveTreeView.cs':'Отрисовка и взаимодействие с деревом ящиков',
'ClientDialogs.cs':'Окна SMTP, контактов и правил',
'ClientMain.cs':'Клиентские команды, HTML, метки, ответ и пересылка',
'ClientModels.cs':'Модели отправителя, контактов, правил и черновиков',
'ClientStore.cs':'Хранение контактов, правил, черновиков, меток и аналитики',
'ClientVisuals.cs':'Общее оформление списков клиента',
'ComposeForm.cs':'Редактор письма, вложения, сохранение и отправка',
'CredentialPolicy.cs':'Настройки защиты паролей Windows DPAPI',
'Dialogs.cs':'Настройки получения и выбор формата импорта',
'FolderDialog.cs':'Выбор папки назначения и создание локальной папки',
'ImportService.cs':'Импорт EML, MBOX, MSG и PST через Outlook COM',
'InputFrame.cs':'Рамка и состояния поля ввода',
'MailActions.cs':'Перемещение, локальная корзина, восстановление и удаление',
'MailboxFiles.cs':'Зеркала ящиков SQLite с оригиналами BLOB',
'MainForm.cs':'Главное окно, фильтры, дерево, списки и операции',
'Models.cs':'Модели ящика, папки, письма, поиска и прогресса',
'NameDialog.cs':'Ввод имени, тега или другого текстового значения',
'NetworkIO.cs':'Контроль сетевого простоя, передачи и отмены',
'Program.cs':'Точка входа, CLI, выбор архива и ограничение повторного запуска',
'ReadState.cs':'Сохранение локальных признаков прочтения',
'SafeMailHtml.cs':'Очистка HTML, разрешение MIME-картинок и WebView2',
'SelectionHeader.cs':'Чекбокс выбора страницы в заголовке списка',
'Sending.cs':'Построение MIME и SMTP-отправка с обработкой неизвестного результата',
'ServerCleanupService.cs':'Полная копия, проверка MIME/UID, подтверждённое удаление IMAP',
'SyncCommand.cs':'Диагностические и служебные CLI-команды',
'SyncService.cs':'Получение IMAP/POP3 с сохранением UID и повтором загрузки',
'Theme.cs':'Палитра, кнопки, поля, календарь и элементы интерфейса',
'UiPreview.cs':'Изолированная съёмка размеров интерфейса и запуск UI-проверок',
'SelfTest.cs':'Импорт, вложения, поиск и нагрузочные проверки тестового архива',
'MailArchive.csproj':'Версия, Windows-target, runtime и прямые NuGet-зависимости',
'app.manifest':'Запуск с правами пользователя и совместимость Windows',
'Собрать.ps1':'Публикация самостоятельного Release EXE в корень checkout',
'docs_inventory.py':'Полный реестр Git-файлов, каталогов и контрольных сумм документов',
'render_diagrams.py':'Воспроизводимое построение настольных и вертикальных SVG-схем',
'documentation.py':'Проверки документации, связей, графики, состава и реестров',
'documentation.yml':'GitHub Actions для документационных проверок',
'DEVELOPMENT.md':'Сборка, служебные CLI-команды и изолированные проверки',
'README.md':'Главный обзор продукта, экранов, возможностей и навигация',
'NOTICE':'Единые сведения WDSR о правообладателе и разработчике',
'.gitignore':'Исключения писем, баз, секретов и результатов сборки',
}
def files():
    raw=subprocess.check_output(['git','-C',str(ROOT),'ls-files','-z','--cached','--others','--exclude-standard'])
    return sorted({s.decode('utf-8') for s in raw.split(b'\0') if s and (ROOT/s.decode('utf-8')).is_file()})
def describe(path):
    if '/menu/' in str(path).replace('\\','/') and str(path).endswith('.svg'):
        import xml.etree.ElementTree as ET
        _menu_title = ET.fromstring((ROOT/str(path)).read_bytes()).find('{http://www.w3.org/2000/svg}title')
        return ('Мобильная графическая кнопка: ' if str(path).endswith('-mobile.svg') else 'Графическая кнопка: ') + (_menu_title.text or '')
    p=PurePosixPath(path)
    if p.name in PURPOSE:return PURPOSE[p.name]
    if path.startswith('src/') and p.name.endswith('Tests.cs'):return 'Изолированные проверки: '+p.stem.replace('Tests','')
    if path.startswith('src/Assets/'):return 'Исходный знак приложения в формате '+p.suffix[1:].upper()
    if path.startswith('screenshots/'):return 'Оригинальный экран 2.3.0; состояние и SHA-256 в docs/SCREENSHOTS.json'
    if path.startswith('Лицензии/'):
        return 'Метаданные NuGet-компонента' if p.suffix=='.nuspec' else 'Уведомление, лицензия или перечень сторонних компонентов'
    if path.startswith('docs/assets/logos/'):return 'Локальный оригинал Devicon / лицензионное уведомление'
    if path.startswith('docs/assets/wdsr/'):return 'Единая социальная кнопка WDSR из образца'
    if path.startswith('docs/assets/mobile/'):return 'Вертикальная схема для узкого экрана: '+p.stem
    if path.startswith('docs/assets/'):return 'Обзорная SVG-графика: '+p.stem
    if path.startswith('docs/schema/'):return 'Пустая воспроизводимая схема '+p.stem+'; без пользовательских записей'
    titles={'INDEX':'Индекс документации','OPERATIONS':'Установка, перенос, копии и восстановление','USER_GUIDE':'Полный каталог пользовательских функций','ARCHITECTURE':'Компоненты, сетевые потоки и фоновые задачи','DATABASE':'Таблицы, столбцы, ключи и форматы данных','DEPENDENCIES':'Версии и лицензии зависимостей','ASSET_SOURCES':'Источники графики и авторство','SCREENSHOTS':'Каталог оригинальных экранов','UI_MAP':'Карта окон, состояний и непокрытых сценариев','CHANGELOG':'Сохранённая история продукта и отдельные редакции документации','STRUCTURE':'Каталоги с прямыми и рекурсивными количествами','FILE_CATALOG':'Назначение каждого файла репозитория','REPOSITORY_INVENTORY':'Машинный перечень файлов и каталогов','DATABASE_SCHEMA':'Машинные столбцы и физические внешние ключи','DOCUMENTS':'Контрольные суммы документации'}
    if path.startswith('docs/') and p.stem in titles:return titles[p.stem]+(' · машинный реестр' if p.suffix=='.json' else '')
    raise ValueError('No file description: '+path)
def table(headers,rows,widths):
    return '<table width="100%"><thead><tr>'+''.join(f'<th align="left" width="{w}">{h}</th>' for h,w in zip(headers,widths))+'</tr></thead><tbody>\n'+''.join('<tr>'+''.join('<td>'+str(c)+'</td>' for c in row)+'</tr>\n' for row in rows)+'</tbody></table>\n'
def content():
    paths=files();dirs=sorted({str(p) for f in paths for p in PurePosixPath(f).parents if str(p)!='.'})
    path_hash=hashlib.sha256('\n'.join(paths).encode()).hexdigest()
    entries=[]
    for d in ['.']+dirs:
        prefix='' if d=='.' else d+'/'
        entries.append(dict(path=d,files_direct=sum(str(PurePosixPath(f).parent)==d for f in paths),files_recursive=sum(f.startswith(prefix) for f in paths),directories_direct=sum(str(PurePosixPath(p).parent)==d for p in dirs),directories_recursive=sum(p.startswith(prefix) and p!=d for p in dirs)))
    payload=dict(branch='main',scope='Git tracked and non-ignored candidate files; runtime excluded',paths_sha256=path_hash,file_count=len(paths),directory_count=len(dirs),files=[dict(path=f,purpose=describe(f)) for f in paths],directories=entries)
    structure='# Структура репозитория\n\n[Индекс](INDEX.md) · [Каждый файл и назначение](FILE_CATALOG.md)\n\n'+f'Ветка `main`: **{len(paths)} файлов, {len(dirs)} каталогов**, корень отдельно. Состав определяется путями Git, а не размером рабочей папки. Идентификатор дерева путей: `{path_hash}`. Сам Git-коммит меняется после обновления реестра; этот идентификатор позволяет сверить состав без самоссылки на ещё не созданный коммит.\n\nРабочие базы, письма, настройки пользователя, секреты, `bin`, `obj`, EXE и результаты тестов исключены. В таблице «Прямо» — только непосредственные элементы; «Всего» — все вложенные элементы. Корень — строка реестра, а не дополнительный каталог.\n\n'
    structure+=table(['Каталог','Файлов прямо / всего','Каталогов прямо / всего'],[[f'<code>{html.escape(e["path"])}</code>',f'{e["files_direct"]} / {e["files_recursive"]}',f'{e["directories_direct"]} / {e["directories_recursive"]}'] for e in entries],[650,175,175])
    catalog='# Назначение всех файлов\n\n[Индекс](INDEX.md) · [Каталоги и количества](STRUCTURE.md)\n\n'+f'{len(paths)} файлов ветки `main`; пути относятся к тому же дереву, что [REPOSITORY_INVENTORY.json](REPOSITORY_INVENTORY.json). Полный перечень не включает runtime-данные.\n\n'
    catalog+=table(['Файл','Назначение'],[[f'<a href="../{html.escape(f)}"><code>{html.escape(f)}</code></a>',html.escape(describe(f))] for f in paths],[330,670])
    checks={f:hashlib.sha256((ROOT/f).read_bytes()).hexdigest() for f in paths if (f=='NOTICE' or f.endswith(('.md','.sql')) or f.startswith('docs/') and f.endswith('.json')) and f not in {'docs/DOCUMENTS.json','docs/REPOSITORY_INVENTORY.json','docs/STRUCTURE.md','docs/FILE_CATALOG.md'}}
    checks.update({'docs/STRUCTURE.md':hashlib.sha256(structure.encode()).hexdigest(),'docs/FILE_CATALOG.md':hashlib.sha256(catalog.encode()).hexdigest()})
    return {'docs/REPOSITORY_INVENTORY.json':json.dumps(payload,ensure_ascii=False,indent=2)+'\n','docs/STRUCTURE.md':structure,'docs/FILE_CATALOG.md':catalog,'docs/DOCUMENTS.json':json.dumps(checks,ensure_ascii=False,indent=2)+'\n'}
def main():
    # Precreate generated paths so the first pass inventories its own complete outputs.
    names=['docs/REPOSITORY_INVENTORY.json','docs/STRUCTURE.md','docs/FILE_CATALOG.md','docs/DOCUMENTS.json']
    for name in names:
        p=ROOT/name
        if not p.exists():
            if '--check' in sys.argv:raise SystemExit('Missing generated file: '+name)
            p.parent.mkdir(parents=True,exist_ok=True);p.write_text('',encoding='utf-8')
    mismatches=[]
    for name,value in content().items():
        p=ROOT/name
        if '--check' in sys.argv:
            if p.read_text(encoding='utf-8')!=value:mismatches.append(name)
        else:p.write_text(value,encoding='utf-8',newline='\n')
    if mismatches:raise SystemExit('Outdated: '+', '.join(mismatches))
    print('Repository inventory '+('verified' if '--check' in sys.argv else 'updated'))
if __name__=='__main__':main()
