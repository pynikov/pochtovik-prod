-- Empty schema generated from version 2.3.0 fixtures; no user data.
PRAGMA foreign_keys=ON;
CREATE TABLE accounts(id INTEGER PRIMARY KEY,name TEXT,protocol TEXT,host TEXT,port INTEGER,security TEXT,login TEXT,secret TEXT);

CREATE TABLE folders(id INTEGER PRIMARY KEY,account_id INTEGER,path TEXT,separator TEXT,display_name TEXT,is_local INTEGER DEFAULT 0,hidden INTEGER DEFAULT 0);

CREATE VIRTUAL TABLE mail_fts USING fts5(subject,sender,recipients,body,content='messages',content_rowid='id',tokenize='unicode61 remove_diacritics 2',prefix='2 3 4');

CREATE TABLE message_locations(message_id INTEGER PRIMARY KEY,folder_id INTEGER,previous_folder_id INTEGER);

CREATE TABLE message_marks(message_id INTEGER PRIMARY KEY,favorite INTEGER NOT NULL DEFAULT 0,tags TEXT NOT NULL DEFAULT '',color TEXT NOT NULL DEFAULT '');

CREATE TABLE message_states(message_id INTEGER PRIMARY KEY,is_read INTEGER NOT NULL);

CREATE TABLE messages(id INTEGER PRIMARY KEY,account_id INTEGER,folder_id INTEGER,source_key TEXT,sender TEXT,recipients TEXT,subject TEXT,date INTEGER,body TEXT,raw_path TEXT,attachments TEXT,has_attachments INTEGER);

CREATE TABLE mirror_meta(key TEXT PRIMARY KEY,value TEXT);

CREATE TABLE originals(path TEXT PRIMARY KEY,sha256 TEXT NOT NULL,content BLOB NOT NULL);

CREATE TABLE source_files(folder_id INTEGER,source_key TEXT,raw_path TEXT);

CREATE INDEX ix_date ON messages(date DESC,id DESC);

CREATE INDEX ix_folder_date ON messages(folder_id,date DESC,id DESC);

CREATE INDEX ix_locations_folder ON message_locations(folder_id);

CREATE TRIGGER md AFTER DELETE ON messages BEGIN INSERT INTO mail_fts(mail_fts,rowid,subject,sender,recipients,body) VALUES('delete',old.id,old.subject,old.sender,old.recipients,old.body);END;

CREATE TRIGGER mi AFTER INSERT ON messages BEGIN INSERT INTO mail_fts(rowid,subject,sender,recipients,body) VALUES(new.id,new.subject,new.sender,new.recipients,new.body);END;
