"""Local SVGs, with separate portrait layouts for GitHub's narrow container."""
from pathlib import Path
import html,json,textwrap
ROOT=Path(__file__).resolve().parents[1]
INK='#073365';BLUE='#0b6c8c';TEAL='#087b83';BG='#f4f8fc'
DESIGNS={
'workflow':('Рабочий путь письма',[('Подключить или импортировать','IMAP · POP3 · EML · MBOX · MSG · PST'),('Сохранить и найти','Оригиналы · вложения · FTS5'),('Прочитать и организовать','HTML · папки · метки · прочтение'),('Ответить или сохранить','SMTP · черновики · экспорт')]),
'product':('Программа и внешние сервисы',[('Пользователь Windows','WinForms · ящики · письмо · редакторы'),('Локальное приложение','Поиск · импорт · отправка · правила'),('Почтовые сервисы','IMAP / POP3 — получение; SMTP — отправка'),('HTML и импорт PST','WebView2 — просмотр; Outlook COM — PST')]),
'components':('Хранение и обработка',[('Прикладные операции','SyncService · ImportService · SendingService'),('Общий каталог SQLite','Настройки · письма · FTS5 · локальные статусы'),('Оригиналы и зеркала','objects/ ↔ Ящики/mailbox-ID.sqlite'),('Проверенная очистка IMAP','Полная копия → проверка → удаление UID')]),
'er':('Основные связи локальной базы',[('accounts → folders','Физический внешний ключ принадлежности'),('accounts + folders → messages','Серверная идентичность и каталог письма'),('messages → состояния и метки','Физические FK: message_states, message_marks'),('messages ⇢ размещение и оригинал','previous_folder_id / raw_path — логические связи')]),
}
def svg(name,title,items,mobile):
    width=360 if mobile else 1000
    margin=18 if mobile else 40
    boxw=width-2*margin
    fsize=20 if mobile else 25
    maxchars=25 if mobile else 66
    pieces=[];positions=[];y=95 if mobile else 94
    for i,(heading,body) in enumerate(items):
        head=textwrap.wrap(heading,width=maxchars) or ['']
        text=textwrap.wrap(body,width=maxchars) or ['']
        height=30+len(head)*29+len(text)*27
        positions.append((y,height))
        pieces.append(f'<rect x="{margin}" y="{y}" width="{boxw}" height="{height}" rx="14" fill="white" stroke="{BLUE}" stroke-width="2"/>')
        ty=y+32
        for line in head:
            pieces.append(f'<text x="{margin+18}" y="{ty}" font-size="{fsize}" font-weight="700" fill="{INK}">{html.escape(line)}</text>');ty+=29
        for line in text:
            pieces.append(f'<text x="{margin+18}" y="{ty}" font-size="{fsize if mobile else 23}" fill="{TEAL}">{html.escape(line)}</text>');ty+=27
        y+=height+44
    edges={'workflow':[(0,1),(1,2),(2,3)],'product':[(0,1),(1,2),(1,3)],'components':[(0,1),(0,2),(1,3),(2,3)],'er':[(0,1),(1,2),(1,3)],'structure':[(0,1),(0,2),(0,3)]}[name]
    branches=0
    for start,end in edges:
        sy,sh=positions[start];ey,eh=positions[end]
        dashed=' stroke-dasharray="6 4"' if name=='er' and end==3 else ''
        if end==start+1:
            path=f'M {width//2} {sy+sh+3} V {ey-8}'
        else:
            right=branches%2==0;branches+=1
            edge=width-margin if right else margin;lane=width-7 if right else 7
            target=edge+7 if right else edge-7
            path=f'M {edge} {sy+sh/2} H {lane} V {ey+eh/2} H {target}'
        pieces.append(f'<path d="{path}" fill="none" stroke="{TEAL}" stroke-width="2"{dashed} marker-end="url(#{name}-arrow)"/>')
    headings=textwrap.wrap(title,width=25 if mobile else 65)
    header=''.join(f'<text x="{margin}" y="{32+i*28}" font-size="{22 if mobile else 29}" font-weight="700" fill="{INK}">{html.escape(line)}</text>' for i,line in enumerate(headings))
    return f'<svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="{y+7}" viewBox="0 0 {width} {y+7}"><title>{html.escape(title)}</title><desc>Обзор; полный состав и пояснения находятся в документации. Версия продукта 2.3.0.</desc><defs><marker id="{name}-arrow" markerWidth="8" markerHeight="8" refX="5" refY="3" orient="auto"><path d="M0,0 L0,6 L6,3 z" fill="{TEAL}"/></marker></defs><rect width="100%" height="100%" fill="{BG}"/><g font-family="Segoe UI,Arial,sans-serif">{header}{"".join(pieces)}</g></svg>\n'
def main():
    designs=dict(DESIGNS)
    inventory=json.loads((ROOT/'docs/REPOSITORY_INVENTORY.json').read_text(encoding='utf-8'))
    designs['structure']=('Дерево исходников и документации',[(f"Всего файлов — {inventory['file_count']} · {inventory['directory_count']} каталогов",'Ветка main; корень считается отдельно'),('src/','Программа · тесты · знак · сборка'),('docs/ и screenshots/','Инструкции · схемы · оригиналы экранов'),('tools/ · tests/ · .github/','Генераторы и проверки документации')])
    for name,(title,items) in designs.items():
        for mobile in [False,True]:
            path=ROOT/'docs/assets'/('mobile' if mobile else '')/(name+'.svg');path.parent.mkdir(parents=True,exist_ok=True);path.write_text(svg(name,title,items,mobile),encoding='utf-8',newline='\n')
    print('Five desktop and five portrait diagrams generated')
if __name__=='__main__':main()
