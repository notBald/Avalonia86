--§v1.0
--§Main
CREATE TABLE FileInfo (
    Creator TEXT NOT NULL PRIMARY KEY,
    Updater TEXT,
    Version NUMERIC NOT NULL
) WITHOUT ROWID;
--§
CREATE TABLE Window (
    ID        TEXT NOT NULL PRIMARY KEY,
    "Top"     REAL NOT NULL,
    "Left"    REAL NOT NULL,
    Height    REAL NOT NULL,
    Width     REAL NOT NULL,
    Maximized BOOLEAN NOT NULL
);
--§
CREATE TABLE AppSettings (
    Field TEXT NOT NULL PRIMARY KEY,
    Value TEXT
);
--§
CREATE TABLE VMs (
    ID INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
    VMPath TEXT NOT NULL UNIQUE,
    VMRoms Text,
    Name TEXT NOT NULL,
    Created TEXT NOT NULL,
    Category TEXT,
    IconPath TEXT,
    LastRun TEXT,
    Uptime TEXT,
    RunCount INTEGER NOT NULL DEFAULT 0,
    Linked BOOLEAN NOT NULL DEFAULT FALSE,
    ExeID INTEGER,
    FOREIGN KEY (ExeID) REFERENCES Executables(ID)
);
--§
CREATE TABLE VMSettings (
    VMID INTEGER NOT NULL,
    Field TEXT NOT NULL,
    Value TEXT,
    CONSTRAINT vm_settings_pk PRIMARY KEY (
        VMID,
        Field
    ),
    FOREIGN KEY(VMID) REFERENCES VMs(ID)
);
--§Version
--§v1.1
CREATE TABLE FileInfo_new (
    Creator TEXT NOT NULL PRIMARY KEY,
    Updater TEXT,
    Version NUMERIC NOT NULL
) WITHOUT ROWID;
--§
INSERT INTO FileInfo_new (Creator, Version)
SELECT Creator, Version FROM FileInfo;
--§
DROP TABLE FileInfo;
--§
ALTER TABLE FileInfo_new RENAME TO FileInfo;
--§
CREATE TABLE VMs_new (
    ID INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
    VMPath TEXT NOT NULL UNIQUE,
    VMRoms Text,
    Name TEXT NOT NULL,
    Created TEXT NOT NULL,
    Category TEXT,
    IconPath TEXT,
    LastRun TEXT,
    Uptime TEXT,
    RunCount INTEGER NOT NULL DEFAULT 0,
    Linked BOOLEAN NOT NULL DEFAULT FALSE,
    ExeID INTEGER,
    FOREIGN KEY (ExeID) REFERENCES Executables(ID)
);
--§
INSERT INTO VMs_new (ID, VMPath, Name, Created, Category, IconPath, LastRun, Uptime, RunCount, Linked)
SELECT ID, VMPath, Name, Created, Category, IconPath, LastRun, Uptime, RunCount, Linked FROM VMs;
--§
DROP TABLE VMs;
--§
ALTER TABLE VMs_new RENAME TO VMs;
--§Main
CREATE TABLE Tag (
    ROWID INTEGER NOT NULL PRIMARY KEY,
    name TEXT NOT NULL UNIQUE,
    description TEXT,
    created DATETIME DEFAULT CURRENT_TIMESTAMP
);
--§
CREATE TABLE TagAttachment (
    vmid INTEGER NOT NULL,
    tag INTEGER NOT NULL,
    PRIMARY KEY (vmid, tag),
    FOREIGN KEY (tag) REFERENCES Tag(rowid),
    FOREIGN KEY (vmid) REFERENCES VMs(id)
) WITHOUT ROWID;
--§
CREATE TABLE Executables (
    ID INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
    IsDef BOOLEAN NOT NULL DEFAULT FALSE,
    Name TEXT,
    VMExe TEXT NOT NULL,
    VMRoms Text,
    "Version" Text,
    Build Text,
    Comment Text,
    Arch Text
);
--§Version
--§v1.2
CREATE TABLE Window_new (
    ID        TEXT NOT NULL PRIMARY KEY,
    "Top"     REAL NOT NULL,
    "Left"    REAL NOT NULL,
    Height    REAL NOT NULL,
    Width     REAL NOT NULL,
    Maximized BOOLEAN NOT NULL
);
--§
INSERT INTO Window_new (ID, "Top", "Left", Height, Width, Maximized)
SELECT 'main', "Top", "Left", Height, Width, Maximized FROM "Window";
--§
DROP TABLE "Window";
--§
ALTER TABLE Window_new RENAME TO "Windows";
--§Main
--§Version
--§v1.3
CREATE TABLE Executables_new (
    ID INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
    IsDef BOOLEAN NOT NULL DEFAULT FALSE,
    Name TEXT,
    VMExe TEXT NOT NULL,
    VMRoms Text,
    VMAssets Text,
    "Version" Text,
    Build Text,
    Comment Text,
    Arch Text
);
--§
INSERT INTO Executables_new (ID, IsDef, Name, VMExe, VMRoms, "Version", Build, Comment, Arch)
SELECT ID, IsDef, Name, VMExe, VMRoms, "Version", Build, Comment, Arch FROM Executables;
--§
DROP TABLE Executables;
--§
ALTER TABLE Executables_new RENAME TO Executables;
--§Main
--§Version
--§v1.4
UPDATE VMs
SET Created = strftime('%Y-%m-%dT%H:%M:%S', Created, 'utc')
WHERE Created IS NOT NULL AND LENGTH(Created) >= 19;
--§
UPDATE VMs
SET LastRun = strftime('%Y-%m-%dT%H:%M:%S', LastRun, 'utc')
WHERE LastRun IS NOT NULL AND LENGTH(LastRun) >= 19;
--§Main