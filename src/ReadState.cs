using Microsoft.Data.Sqlite;

namespace MailArchive;

public sealed partial class ArchiveStore
{
    public int SetReadState(IEnumerable<long> ids,bool isRead)
    {
        using var db=Open();using var tx=db.BeginTransaction();Choose(db,tx,ids);
        using var cmd=db.CreateCommand();cmd.Transaction=tx;
        cmd.CommandText="""
        INSERT INTO message_states(message_id,is_read)
        SELECT m.id,$read FROM messages m LEFT JOIN message_states s ON s.message_id=m.id
        WHERE m.id IN(SELECT id FROM chosen_messages) AND COALESCE(s.is_read,0)<>$read
        ON CONFLICT(message_id) DO UPDATE SET is_read=excluded.is_read;
        """;
        cmd.Parameters.AddWithValue("$read",isRead?1:0);var changed=cmd.ExecuteNonQuery();tx.Commit();return changed;
    }
}
