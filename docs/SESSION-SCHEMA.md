# GroupLab's storage schema

**Schema version 8.** `DESIGN.md` section 15: "Storage is SQLite with a documented schema and full JSON export." This is the document; `src/GroupLab.Core/Records/SessionStore.cs` creates the database, and `SessionSchemaTests` fails if the statements below differ from what it creates.

## Where it lives

One SQLite file, `grouplab.db`, in the application's data folder beside `settings.json`.

On the first open, a record book from before the database, `records.json`, is copied into it and renamed `records.pre-database.json`. It is kept as a backup and never deleted. The `meta` table records that the move was made, so it is made once.

## The statements

```sql
CREATE TABLE meta (key TEXT PRIMARY KEY, value TEXT NOT NULL);
CREATE TABLE rifles (name TEXT PRIMARY KEY COLLATE NOCASE, click_value REAL NOT NULL, click_unit TEXT NOT NULL, sight_height_in REAL, zero_distance_yd REAL, twist_in REAL, twist_direction INTEGER, firearm TEXT, manufacturer TEXT, cartridge TEXT, barrel_length_in REAL, scope TEXT, stock TEXT, notes TEXT, barrel_on TEXT, previous_zeros TEXT, scope_travel REAL, scope_travel_kind TEXT, rail_cant REAL, sight_scale_factor REAL, weight_as_fired_lb REAL);
CREATE TABLE barrels (name TEXT PRIMARY KEY COLLATE NOCASE, rifle TEXT, rounds INTEGER NOT NULL, length_in REAL, twist_in REAL, twist_direction INTEGER, installed TEXT, notes TEXT);
CREATE TABLE loads (name TEXT PRIMARY KEY COLLATE NOCASE, components TEXT, muzzle_velocity_fps REAL, muzzle_velocity_sd_fps REAL, ballistic_coefficient REAL, drag_model TEXT, bc_reference TEXT, bullet_weight_gr REAL, bullet_length_in REAL, bullet_diameter_in REAL, muzzle_velocity_sd_from TEXT, bullet_name TEXT, brass_manufacturer TEXT, brass_cartridge TEXT, powder TEXT, powder_charge_gr REAL, overall_length_in REAL, base_to_ogive_in REAL, primer TEXT, notes TEXT, min_expansion_fps REAL, price_per_shot REAL, batch_number TEXT);
CREATE TABLE sessions (id INTEGER PRIMARY KEY, created_utc TEXT NOT NULL, shot_date TEXT, sheet_name TEXT NOT NULL, definition_id TEXT, definition_json TEXT, distance_in REAL, rifle TEXT, barrel TEXT, load TEXT, calibre_in REAL, marking_json TEXT NOT NULL, shot_count INTEGER NOT NULL, mean_radius_in REAL, mean_radius_lower_in REAL, mean_radius_upper_in REAL, image_path TEXT, image_sha256 TEXT, proof_image BLOB, proof_image_type TEXT);
CREATE TABLE chronograph_strings (id INTEGER PRIMARY KEY, session_id INTEGER NOT NULL REFERENCES sessions(id) ON DELETE CASCADE, source TEXT NOT NULL, recorded_utc TEXT);
CREATE TABLE chronograph_shots (string_id INTEGER NOT NULL REFERENCES chronograph_strings(id) ON DELETE CASCADE, ordinal INTEGER NOT NULL, velocity_fps REAL NOT NULL, PRIMARY KEY (string_id, ordinal));
CREATE TABLE shot_velocities (session_id INTEGER NOT NULL REFERENCES sessions(id) ON DELETE CASCADE, shot_id INTEGER NOT NULL, string_id INTEGER NOT NULL, ordinal INTEGER NOT NULL, PRIMARY KEY (session_id, shot_id), FOREIGN KEY (string_id, ordinal) REFERENCES chronograph_shots(string_id, ordinal) ON DELETE CASCADE);
CREATE INDEX sessions_rifle ON sessions(rifle);
CREATE INDEX sessions_load ON sessions(load);
CREATE TABLE sync_records (kind TEXT NOT NULL, key TEXT NOT NULL, hash TEXT, vector TEXT NOT NULL, deleted_utc TEXT, written TEXT, PRIMARY KEY (kind, key));
CREATE TABLE sync_seen (file TEXT PRIMARY KEY, applied_utc TEXT NOT NULL);
CREATE TABLE sync_conflicts (id INTEGER PRIMARY KEY, kind TEXT NOT NULL, key TEXT NOT NULL, vector TEXT NOT NULL, payload TEXT, from_device TEXT NOT NULL, found_utc TEXT NOT NULL);
CREATE TABLE sync_kept (id INTEGER PRIMARY KEY, kind TEXT NOT NULL, key TEXT NOT NULL, payload TEXT NOT NULL, why TEXT NOT NULL, kept_utc TEXT NOT NULL);
CREATE TABLE pools (id INTEGER PRIMARY KEY, key TEXT NOT NULL UNIQUE, created_utc TEXT NOT NULL, sheets_json TEXT NOT NULL, choices_json TEXT);
```

## What each table holds

- **`meta`:** `schema_version`, `records_migrated` once the old record file has been read in, and `barrels_on_rifles` once every barrel has been put under a rifle (entry 407 section 5), with what that did in one line.
- **Barrels under their rifle** (entry 407 section 5): every barrel names its rifle in `barrels.rifle`, and `rifles.barrel_on` names the one on it now. The rifle's `barrel_length_in`, `twist_in` and `twist_direction` are copied from that barrel, which is where the ballistic solver reads them.
- **`rifles`, `barrels`, `loads`:** the person's records, keyed by name without regard to case, as a person refers to them. `muzzle_velocity_sd_from` is in words, and is set only where GroupLab worked the SD out from a chronograph string. The solver's fields are all optional (`NOTES-FROM-PLANNING.md` entry 112 section 4). A record without them simply cannot use the solver.
- **`sessions`:** one analysed sheet each (entry 112 section 1), in `DESIGN.md` section 18's three tiers.
  - **Geometry, always:** `marking_json`, the marking with every edit and exclusion, in the marking file's own format. Since entry 416 the
    marking also carries the session's own conditions on the day (`conditions`: temperature, altitude or station pressure, humidity and
    shot angle, each only where entered, and whether they came from the last sheet). They live in the marking rather than in columns of
    their own, so the schema is unchanged and a session shared, exported or opened on the other device carries them; an older build reading
    such a marking ignores them. Saving a session again updates its row in place, so its chronograph readings stay.
  - **The figures as computed:** in the marking, with the list's columns `shot_count` and `mean_radius_*` beside it.
  - **The definition:** `definition_json` keeps the sheet the session was analysed against, so a person's sheet deleted later leaves the session readable.
  - **A proof image of about 150 dpi,** by default: `proof_image` and its type.
  - **The full-resolution original only by path and SHA-256:** `image_path` and `image_sha256`, never a copy.
- **`chronograph_strings` and `chronograph_shots`:** a chronograph's readings as their own ordered list, per session.
- **`shot_velocities`:** the explicit mapping from a session's shot to one reading of one string.
- **Synchronization's own four** (entry 461 section 3, `SessionStore.Sync.cs`, `SyncEngine`), none reached from any screen yet:
  `sync_records`, each record the export carries (`kind` is `session`, `rifle`, `barrel`, `load`, `sheet`, `setting` or `pool`; a session's
  `key` is `DataExport.Identity`, the others' their name in lower case) with its content's SHA-256, its revision (`vector`, the count
  of changes each device made, as JSON) and the revision last written to the folder, and when it was taken away; `sync_seen`, the
  other devices' change files already read; `sync_conflicts`, another device's version of a record changed here too, waiting for the
  person (no `payload` where it is a note: a deletion on one device of a record changed on the other, settled by keeping the change);
  `sync_kept`, every record a merge replaced or took away, whole, as it was. The `meta` table also holds `sync_device`, this device's
  name in the folder.
- **`pools`** (entry 495, question 113 answered (b), `SessionStore.Pools.cs`, `SessionPools`): a pooled set of sheets as a record of its
  own, never a session. `key` names it on every device (sixteen hex digits at random); `sheets_json` lists its sheets in order by
  their identity across devices (`DataExport.Identity`: made when, on which sheet, from which picture), never a copy of their shots;
  `choices_json` says how they are pooled (`{"as":"set"}`, with each sheet's number in the set where its marking may not say, or
  `{"as":"pictures"}`, each its own sheet in order). Its figures are never stored: they are worked out from its sheets each time it
  opens, so a hole fixed on one sheet changes the pool too. Deleting a session takes it out of every pool in the same transaction;
  synchronization carries a pool as kind `pool`, keyed by `key`.

**Section 15's rule is why these last three exist before Xero import does:** "the shot sequence and the chronograph sequence are separate ordered lists that get reconciled, never assumed to align." Adding import needs no migration of any session.

## The JSON export

`SessionStore.Export` writes everything as one document:
- `format` and `schemaVersion`;
- the rifles, barrels and loads, every field (until version 8 a load's bullet, brass, powder, charge, primer, lengths and notes, a rifle's kind,
  maker, cartridge, scope, stock and notes, and a barrel's date and notes were left out; an older export still reads, without them);
- every session, with its proof image in base64;
- every pooled set (`pools`), with its id, key, sheets and choices;
- the chronograph strings and the mapping.

`SessionStore.Import` reads it back into an empty database, keeping every id. `SessionStoreTests` holds the round trip exact, byte for byte. An export of version 2 still reads, its barrels put under their rifles as an upgraded database's are; any other version is refused with the reason.

## Changing the schema

A change raises the version and adds a migration from the version before. It changes this document in the same commit, and the test holds the two together.

**A database is brought up to this version when it is opened**, by `SessionStore.Upgrades`, oldest step first, in one transaction with the version itself. A database of a newer version is refused with its number, because this GroupLab cannot know what it holds. **Before any upgrade, the whole database is copied beside itself** as `grouplab.pre-vN.db` (N the version it had), by SQLite's own `VACUUM INTO`; GroupLab never overwrites or deletes that copy, and `docs/RESTORE.md` says how to put it back.

| From | To | What it does | Why |
|---|---|---|---|
| 1 | 2 | `ALTER TABLE loads ADD COLUMN muzzle_velocity_sd_from TEXT` | A velocity SD worked out from a chronograph string says where it came from, rather than looking like a figure somebody typed (`NOTES-FROM-PLANNING.md` entry 115 section 3). |
| 2 | 3 | `ALTER TABLE ... ADD COLUMN` for each column added to `rifles`, `barrels` and `loads` above, in their order | Barrels under their rifle, with the one on now (entry 407 section 5). The Equipment screen's fields from entry 131 section 7 had never reached the database, so a barrel's length and twist, a rifle's cartridge and scope and a load's powder and charge were dropped at every save; they are kept now. After the upgrade, `BarrelMigration` puts every barrel under a rifle once. |
| 3 | 4 | `ALTER TABLE rifles ADD COLUMN previous_zeros TEXT`, `ALTER TABLE loads ADD COLUMN min_expansion_fps REAL` | A zero kept from the point blank view keeps the one it replaced, newest first as JSON, so it can be put back; a load's least expansion velocity, from the bullet's maker, ends the point blank distances where the bullet stops opening (`NOTES-FROM-PLANNING.md` entry 455). |
| 7 | 8 | `ALTER TABLE loads ADD COLUMN price_per_shot REAL`, `ALTER TABLE loads ADD COLUMN batch_number TEXT` | What a shot of the load costs, in the person's own currency, and the batch or lot number on the box (GitHub issue 2, point 5). |
| 6 | 7 | the `CREATE TABLE pools` statement above | A pooled set saved as a record of its own, never a session, so Session records keeps it, Compare takes it and it travels in a shared file, an export and sync (entry 495, question 113 answered (b), error reports 46 and 47). |
| 5 | 6 | the four `CREATE TABLE sync_...` statements above | Synchronization through a folder the person's cloud client syncs, option A of `docs/notes/sync-options.md`, chosen by Alan on 2026-10-20 (entry 461 section 3): each record's revision, the files read, the versions waiting for the person and every record a merge changed, kept. |
| 4 | 5 | `ALTER TABLE rifles ADD COLUMN` for `scope_travel`, `scope_travel_kind`, `rail_cant`, `sight_scale_factor` and `weight_as_fired_lb` | A rifle's scope and mount: its elevation travel (in the scope's unit, the whole of it or the most up from the zero), its rail's cant, its sight scale factor from a tracking test, and its weight as fired for Top Gun (`NOTES-FROM-PLANNING.md` entry 456). |
