-- Empty schema generated from version 2.3.0 fixtures; no user data.
PRAGMA foreign_keys=ON;
CREATE TABLE account_revisions(account_id INTEGER PRIMARY KEY REFERENCES accounts(id) ON DELETE CASCADE,revision INTEGER NOT NULL);

CREATE TABLE accounts(id INTEGER PRIMARY KEY, name TEXT NOT NULL, protocol TEXT NOT NULL, host TEXT NOT NULL, port INTEGER NOT NULL, security TEXT NOT NULL, login TEXT NOT NULL, secret TEXT NOT NULL);

CREATE TABLE client_preferences(key TEXT PRIMARY KEY,value TEXT NOT NULL);

CREATE TABLE contacts(id INTEGER PRIMARY KEY,account_id INTEGER REFERENCES accounts(id) ON DELETE CASCADE,name TEXT NOT NULL,email TEXT NOT NULL,notes TEXT NOT NULL);

CREATE TABLE drafts(id INTEGER PRIMARY KEY,account_id INTEGER NOT NULL REFERENCES accounts(id) ON DELETE CASCADE,recipients TEXT NOT NULL,cc TEXT NOT NULL,bcc TEXT NOT NULL,subject TEXT NOT NULL,body TEXT NOT NULL,attachments TEXT NOT NULL,status TEXT NOT NULL,updated INTEGER NOT NULL,include_signature INTEGER NOT NULL DEFAULT 1);

CREATE TABLE folders(id INTEGER PRIMARY KEY, account_id INTEGER NOT NULL REFERENCES accounts(id), path TEXT NOT NULL, separator TEXT NOT NULL, display_name TEXT NOT NULL DEFAULT '', is_local INTEGER NOT NULL DEFAULT 0, hidden INTEGER NOT NULL DEFAULT 0, UNIQUE(account_id,path));

CREATE VIRTUAL TABLE mail_fts USING fts5(subject,sender,recipients,body,content='messages',content_rowid='id',tokenize='unicode61 remove_diacritics 2',prefix='2 3 4');

CREATE TABLE mail_rules(id INTEGER PRIMARY KEY,account_id INTEGER NOT NULL REFERENCES accounts(id) ON DELETE CASCADE,kind TEXT NOT NULL,needle TEXT NOT NULL,folder_id INTEGER NOT NULL REFERENCES folders(id) ON DELETE CASCADE,enabled INTEGER NOT NULL DEFAULT 1);

CREATE TABLE message_locations(message_id INTEGER PRIMARY KEY REFERENCES messages(id) ON DELETE CASCADE,folder_id INTEGER NOT NULL REFERENCES folders(id),previous_folder_id INTEGER);

CREATE TABLE message_marks(message_id INTEGER PRIMARY KEY REFERENCES messages(id) ON DELETE CASCADE,favorite INTEGER NOT NULL DEFAULT 0,tags TEXT NOT NULL DEFAULT '',color TEXT NOT NULL DEFAULT '');

CREATE TABLE message_states(message_id INTEGER PRIMARY KEY REFERENCES messages(id) ON DELETE CASCADE,is_read INTEGER NOT NULL CHECK(is_read IN(0,1)));

CREATE TABLE messages(id INTEGER PRIMARY KEY, account_id INTEGER NOT NULL REFERENCES accounts(id), folder_id INTEGER NOT NULL REFERENCES folders(id), source_key TEXT NOT NULL, sender TEXT NOT NULL, recipients TEXT NOT NULL, subject TEXT NOT NULL, date INTEGER NOT NULL, body TEXT NOT NULL, raw_path TEXT NOT NULL, attachments TEXT NOT NULL, has_attachments INTEGER NOT NULL, UNIQUE(folder_id,source_key));

CREATE TABLE sender_settings(account_id INTEGER PRIMARY KEY REFERENCES accounts(id) ON DELETE CASCADE,display_name TEXT NOT NULL,from_address TEXT NOT NULL,smtp_host TEXT NOT NULL,smtp_port INTEGER NOT NULL,smtp_security TEXT NOT NULL,smtp_login TEXT NOT NULL,smtp_secret TEXT NOT NULL,signature TEXT NOT NULL);

CREATE TABLE source_files(folder_id INTEGER NOT NULL REFERENCES folders(id),source_key TEXT NOT NULL,raw_path TEXT NOT NULL,PRIMARY KEY(folder_id,source_key));

CREATE INDEX ix_contacts_book ON contacts(account_id,email COLLATE NOCASE);

CREATE INDEX ix_locations_folder ON message_locations(folder_id);

CREATE INDEX ix_messages_account_date ON messages(account_id,date DESC,id DESC);

CREATE INDEX ix_messages_attachment ON messages(has_attachments,date DESC);

CREATE INDEX ix_messages_date ON messages(date DESC,id DESC);

CREATE INDEX ix_messages_folder_date ON messages(folder_id,date DESC,id DESC);

CREATE TRIGGER messages_delete AFTER DELETE ON messages BEGIN INSERT INTO mail_fts(mail_fts,rowid,subject,sender,recipients,body) VALUES('delete',old.id,old.subject,old.sender,old.recipients,old.body); END;

CREATE TRIGGER messages_insert AFTER INSERT ON messages BEGIN INSERT INTO mail_fts(rowid,subject,sender,recipients,body) VALUES(new.id,new.subject,new.sender,new.recipients,new.body); END;

CREATE TRIGGER revision_folder_delete AFTER DELETE ON folders BEGIN INSERT INTO account_revisions VALUES(old.account_id,1) ON CONFLICT(account_id) DO UPDATE SET revision=revision+1;END;

CREATE TRIGGER revision_folder_insert AFTER INSERT ON folders BEGIN INSERT INTO account_revisions VALUES(new.account_id,1) ON CONFLICT(account_id) DO UPDATE SET revision=revision+1;END;

CREATE TRIGGER revision_folder_update AFTER UPDATE ON folders BEGIN INSERT INTO account_revisions VALUES(new.account_id,1) ON CONFLICT(account_id) DO UPDATE SET revision=revision+1;END;

CREATE TRIGGER revision_location_delete AFTER DELETE ON message_locations BEGIN INSERT INTO account_revisions SELECT account_id,1 FROM messages WHERE id=old.message_id ON CONFLICT(account_id) DO UPDATE SET revision=revision+1; END;

CREATE TRIGGER revision_location_insert AFTER INSERT ON message_locations BEGIN INSERT INTO account_revisions SELECT account_id,1 FROM messages WHERE id=new.message_id ON CONFLICT(account_id) DO UPDATE SET revision=revision+1; END;

CREATE TRIGGER revision_location_update AFTER UPDATE ON message_locations BEGIN INSERT INTO account_revisions SELECT account_id,1 FROM messages WHERE id=new.message_id ON CONFLICT(account_id) DO UPDATE SET revision=revision+1; END;

CREATE TRIGGER revision_mark_delete AFTER DELETE ON message_marks BEGIN INSERT INTO account_revisions SELECT account_id,1 FROM messages WHERE id=old.message_id ON CONFLICT(account_id) DO UPDATE SET revision=revision+1;END;

CREATE TRIGGER revision_mark_insert AFTER INSERT ON message_marks BEGIN INSERT INTO account_revisions SELECT account_id,1 FROM messages WHERE id=new.message_id ON CONFLICT(account_id) DO UPDATE SET revision=revision+1;END;

CREATE TRIGGER revision_mark_update AFTER UPDATE ON message_marks BEGIN INSERT INTO account_revisions SELECT account_id,1 FROM messages WHERE id=new.message_id ON CONFLICT(account_id) DO UPDATE SET revision=revision+1;END;

CREATE TRIGGER revision_message_delete AFTER DELETE ON messages BEGIN INSERT INTO account_revisions VALUES(old.account_id,1) ON CONFLICT(account_id) DO UPDATE SET revision=revision+1; END;

CREATE TRIGGER revision_message_insert AFTER INSERT ON messages BEGIN INSERT INTO account_revisions VALUES(new.account_id,1) ON CONFLICT(account_id) DO UPDATE SET revision=revision+1; END;

CREATE TRIGGER revision_state_delete AFTER DELETE ON message_states BEGIN INSERT INTO account_revisions SELECT account_id,1 FROM messages WHERE id=old.message_id ON CONFLICT(account_id) DO UPDATE SET revision=revision+1;END;

CREATE TRIGGER revision_state_insert AFTER INSERT ON message_states BEGIN INSERT INTO account_revisions SELECT account_id,1 FROM messages WHERE id=new.message_id ON CONFLICT(account_id) DO UPDATE SET revision=revision+1;END;

CREATE TRIGGER revision_state_update AFTER UPDATE ON message_states BEGIN INSERT INTO account_revisions SELECT account_id,1 FROM messages WHERE id=new.message_id ON CONFLICT(account_id) DO UPDATE SET revision=revision+1;END;
