using Microsoft.Data.Sqlite;

using Skating.Core;

namespace Skating.Persistence
{
    internal sealed class SqliteAthleteDeletionStore(string databasePath)
    {
        private readonly SkatingDatabase _database = new(databasePath);

        internal AthleteDeletionPreview Preview(Guid id)
        {
            using var session = new PerformanceSession(_database, readOnly: true);
            return ReadPreview(session, id);
        }

        internal string Delete(AthleteDeletionPreview preview)
        {
            ArgumentNullException.ThrowIfNull(preview);
            using var session = new PerformanceSession(_database);
            var current = ReadPreview(session, preview.AthleteId);
            if (current.AthleteName != preview.AthleteName || !current.Impacts.SequenceEqual(preview.Impacts))
            {
                throw new InvalidOperationException("Le iscrizioni sono cambiate. Riaprire l'anteprima prima di eliminare l'atleta.");
            }

            var backupPath = $"{Path.GetFullPath(databasePath)}.before-athlete-delete-{preview.AthleteId:N}-{Guid.NewGuid():N}.bak";
            // Il lock di scrittura impedisce modifiche concorrenti; una connessione separata legge lo stato pre-operazione per il backup SQLite.
            using (var source = _database.Open(SqliteOpenMode.ReadOnly))
            using (var backup = new SkatingDatabase(backupPath).Open(SqliteOpenMode.ReadWriteCreate))
            {
                source.BackupDatabase(backup);
            }

            foreach (var impact in current.Impacts)
            {
                var id = impact.ChoreographyId.ToString();
                session.Execute("UPDATE PerformanceBlock SET IsConfirmed = 0\nWHERE Number = (SELECT Block FROM Performance WHERE ChoreographyId = $id);", ("$id", id));
                session.Execute("DELETE FROM ChoreographyAthlete\nWHERE ChoreographyId = $id AND AthleteId = $athlete;", ("$id", id), ("$athlete", preview.AthleteId.ToString()));
                if (impact.ResultComposition is CompositionKind composition)
                {
                    session.Execute("UPDATE Choreography SET Composition = $composition\nWHERE Id = $id;", ("$composition", (int)composition), ("$id", id));
                }
                else
                {
                    var order = session.Scalar("SELECT OrderIndex\nFROM Performance\nWHERE ChoreographyId = $id;", ("$id", id));
                    session.Execute("DELETE FROM Performance\nWHERE ChoreographyId = $id; DELETE FROM Choreography\nWHERE Id = $id;", ("$id", id));
                    if (order > 0)
                    {
                        session.Execute("UPDATE Performance SET OrderIndex = OrderIndex - 1\nWHERE OrderIndex > $order;", ("$order", order));
                    }
                }
            }

            foreach (var impact in current.Impacts.Where(item => item.ResultComposition is not null))
            {
                if (session.Scalar("""
                    SELECT COUNT(*)
                    FROM Choreography AS changed
                        JOIN Choreography AS other ON other.Id <> changed.Id AND other.Name = changed.Name COLLATE SKATING_NAME
                            AND other.DisciplineId = changed.DisciplineId AND other.CategoryId = changed.CategoryId AND other.LevelId = changed.LevelId
                    WHERE changed.Id = $id
                        AND NOT EXISTS (SELECT AthleteId FROM ChoreographyAthlete WHERE ChoreographyId = changed.Id EXCEPT SELECT AthleteId FROM ChoreographyAthlete WHERE ChoreographyId = other.Id)
                        AND NOT EXISTS (SELECT AthleteId FROM ChoreographyAthlete WHERE ChoreographyId = other.Id EXCEPT SELECT AthleteId FROM ChoreographyAthlete WHERE ChoreographyId = changed.Id);
                    """, ("$id", impact.ChoreographyId.ToString())) != 0)
                {
                    throw new InvalidOperationException($"La rimozione produrrebbe una coreografia duplicata: «{impact.Name}». Rinominare o correggere le iscrizioni prima di riprovare. Nessuna modifica applicata.");
                }
            }

            session.Execute("DELETE FROM Athlete\nWHERE Id = $id;", ("$id", preview.AthleteId.ToString()));
            session.Execute("DELETE FROM PerformanceBlock\nWHERE Number NOT IN (SELECT Block FROM Performance);");
            session.Execute(SkatingDatabase.SynchronizeRaces);
            session.Commit();
            return backupPath;
        }

        private static AthleteDeletionPreview ReadPreview(PerformanceSession session, Guid id)
        {
            if (session.Scalar("SELECT IsStarted\nFROM EventState;") != 0)
            {
                throw new InvalidOperationException("La manifestazione è avviata: non è possibile eliminare atleti o modificare la composizione delle coreografie.");
            }

            using var athleteCommand = session.Command("SELECT LastName || ' ' || FirstName\nFROM Athlete\nWHERE Id = $id;", ("$id", id.ToString()));
            var name = athleteCommand.ExecuteScalar() as string ?? throw new InvalidOperationException("L'atleta non esiste più. Aggiornare l'elenco.");
            using var command = session.Command("""
                SELECT choreography.Id, choreography.Name, school.Name, discipline.Name, category.Name, level.Name,
                    (SELECT COUNT(*) FROM ChoreographyAthlete WHERE ChoreographyId = choreography.Id), choreography.Composition,
                    (SELECT group_concat(AthleteId, ',') FROM (SELECT AthleteId FROM ChoreographyAthlete WHERE ChoreographyId = choreography.Id ORDER BY AthleteId))
                FROM Choreography AS choreography
                    JOIN School AS school ON school.Id = choreography.SchoolId
                    JOIN Discipline AS discipline ON discipline.Id = choreography.DisciplineId
                    JOIN Category AS category ON category.Id = choreography.CategoryId
                    JOIN Level AS level ON level.Id = choreography.LevelId
                WHERE EXISTS (SELECT 1 FROM ChoreographyAthlete WHERE ChoreographyId = choreography.Id AND AthleteId = $id)
                ORDER BY choreography.Id;
                """, ("$id", id.ToString()));
            using var reader = command.ExecuteReader();
            List<AthleteDeletionImpact> impacts = [];
            while (reader.Read())
            {
                impacts.Add(new AthleteDeletionImpact(Guid.Parse(reader.GetString(0)), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.GetString(5),
                    reader.GetInt32(6), (CompositionKind)reader.GetInt32(7), reader.GetString(8)));
            }

            return new AthleteDeletionPreview(id, name, impacts.AsReadOnly());
        }
    }
}
