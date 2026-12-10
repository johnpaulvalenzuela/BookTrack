-- ============================================================
--  BookTrack - Library Borrowing Management System
--  Database script for MySQL (works on MySQL 5.7+/8.x and XAMPP's MariaDB)
--
--  HOW TO RUN
--    phpMyAdmin : Import tab -> choose this file -> Go
--    Workbench  : File -> Open SQL Script -> run all (lightning icon)
--    CLI        : mysql -u root -p < booktrack.sql
--
--  The script is safe to run more than once: tables are created only
--  if missing and sample rows use fixed IDs with INSERT IGNORE.
-- ============================================================

CREATE DATABASE IF NOT EXISTS booktrack_db
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;

USE booktrack_db;

-- ------------------------------------------------------------
--  OPTIONAL FULL RESET (erases ALL data). Uncomment only if you
--  want to rebuild everything from scratch.
-- ------------------------------------------------------------
-- DROP VIEW  IF EXISTS vw_DashboardCounts;
-- DROP VIEW  IF EXISTS vw_OverdueItems;
-- DROP VIEW  IF EXISTS vw_BorrowDetails;
-- DROP TABLE IF EXISTS BorrowRecords;
-- DROP TABLE IF EXISTS Members;
-- DROP TABLE IF EXISTS Books;
-- DROP TABLE IF EXISTS Users;

-- ============================================================
--  1. TABLES
-- ============================================================

-- Staff who log in to the system (Admin or Librarian)
CREATE TABLE IF NOT EXISTS Users (
    UserId        INT AUTO_INCREMENT PRIMARY KEY,
    Username      VARCHAR(50)  NOT NULL,
    PasswordHash  VARCHAR(255) NOT NULL,
    Role          ENUM('Admin','Librarian') NOT NULL DEFAULT 'Librarian',
    CreatedAt     TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT uq_users_username UNIQUE (Username)
) ENGINE=InnoDB;

-- Library books
CREATE TABLE IF NOT EXISTS ActivityLog (
    ActivityId INT AUTO_INCREMENT PRIMARY KEY,
    Username VARCHAR(50) NOT NULL,
    Action VARCHAR(50) NOT NULL,
    Details TEXT NOT NULL,
    CreatedAt TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS Books (
    BookId           INT AUTO_INCREMENT PRIMARY KEY,
    Title            VARCHAR(150) NOT NULL,
    Author           VARCHAR(100) NOT NULL,
    Category         VARCHAR(50)  NULL,
    CopiesAvailable  INT          NOT NULL DEFAULT 0,
    CreatedAt        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT chk_books_copies CHECK (CopiesAvailable >= 0),
    INDEX idx_books_title (Title),
    INDEX idx_books_author (Author),
    INDEX idx_books_category (Category)
) ENGINE=InnoDB;

-- Library members (people who borrow; they do not log in)
CREATE TABLE IF NOT EXISTS Members (
    MemberId    INT AUTO_INCREMENT PRIMARY KEY,
    FullName    VARCHAR(100) NOT NULL,
    ContactNo   VARCHAR(20)  NULL,
    MemberType  ENUM('Student','Faculty') NOT NULL,
    CreatedAt   TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    INDEX idx_members_name (FullName)
) ENGINE=InnoDB;

-- Every borrow transaction. ReturnDate IS NULL means the book is still out.
CREATE TABLE IF NOT EXISTS BorrowRecords (
    RecordId    INT AUTO_INCREMENT PRIMARY KEY,
    BookId      INT           NOT NULL,
    MemberId    INT           NOT NULL,
    BorrowDate  DATE          NOT NULL,
    DueDate     DATE          NOT NULL,
    ReturnDate  DATE          NULL,
    Fine        DECIMAL(8,2)  NOT NULL DEFAULT 0.00,
    CONSTRAINT fk_borrow_book   FOREIGN KEY (BookId)   REFERENCES Books(BookId)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT fk_borrow_member FOREIGN KEY (MemberId) REFERENCES Members(MemberId)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT chk_borrow_dates CHECK (DueDate >= BorrowDate),
    CONSTRAINT chk_borrow_fine  CHECK (Fine >= 0),
    INDEX idx_borrow_member (MemberId),
    INDEX idx_borrow_book (BookId),
    INDEX idx_borrow_return (ReturnDate),
    INDEX idx_borrow_due (DueDate)
) ENGINE=InnoDB;

-- ============================================================
--  2. VIEWS (ready-made queries for the grids and dashboard)
-- ============================================================

-- All borrow records joined with member and book names
CREATE OR REPLACE VIEW vw_BorrowDetails AS
SELECT  br.RecordId,
        br.BookId,
        b.Title        AS BookTitle,
        br.MemberId,
        m.FullName     AS MemberName,
        m.MemberType,
        br.BorrowDate,
        br.DueDate,
        br.ReturnDate,
        br.Fine,
        CASE
            WHEN br.ReturnDate IS NOT NULL THEN 'Returned'
            WHEN br.DueDate < CURDATE()    THEN 'Overdue'
            ELSE 'Borrowed'
        END AS Status
FROM BorrowRecords br
JOIN Books   b ON b.BookId   = br.BookId
JOIN Members m ON m.MemberId = br.MemberId;

-- Items not yet returned and already past their due date.
-- The fine amount itself is computed in C# (polymorphic ComputeFine()).
CREATE OR REPLACE VIEW vw_OverdueItems AS
SELECT  RecordId, MemberId, MemberName, MemberType,
        BookId, BookTitle, BorrowDate, DueDate,
        DATEDIFF(CURDATE(), DueDate) AS DaysOverdue
FROM vw_BorrowDetails
WHERE ReturnDate IS NULL
  AND DueDate < CURDATE();

-- One row of totals for the dashboard cards
CREATE OR REPLACE VIEW vw_DashboardCounts AS
SELECT
    (SELECT COUNT(*) FROM Books)                                              AS TotalBooks,
    (SELECT COUNT(*) FROM Members)                                            AS TotalMembers,
    (SELECT COUNT(*) FROM BorrowRecords WHERE ReturnDate IS NULL)             AS CurrentlyBorrowed,
    (SELECT COUNT(*) FROM BorrowRecords
      WHERE ReturnDate IS NULL AND DueDate < CURDATE())                       AS OverdueItems;

-- ============================================================
--  3. SAMPLE DATA (so the demo never starts with empty screens)
-- ============================================================

-- Staff accounts. Passwords are stored as SHA-256 hashes, never plain text.
--   admin      / admin123
--   librarian  / lib123
INSERT IGNORE INTO Users (UserId, Username, PasswordHash, Role) VALUES
(1, 'admin',     SHA2('admin123', 256), 'Admin'),
(2, 'librarian', SHA2('lib123',   256), 'Librarian');

-- Copies below already account for the books currently on loan.
INSERT IGNORE INTO Books (BookId, Title, Author, Category, CopiesAvailable) VALUES
(1,  'Noli Me Tangere',                  'Jose Rizal',            'Literature',  4),
(2,  'El Filibusterismo',                'Jose Rizal',            'Literature',  4),
(3,  'Introduction to Algorithms',       'Thomas H. Cormen',      'Technology',  2),
(4,  'Clean Code',                       'Robert C. Martin',      'Technology',  1),
(5,  'A Brief History of Time',          'Stephen Hawking',       'Science',     4),
(6,  'Calculus: Early Transcendentals',  'James Stewart',         'Mathematics', 2),
(7,  'Philippine History',               'Teodoro Agoncillo',     'History',     4),
(8,  'Harry Potter and the Sorcerer''s Stone', 'J.K. Rowling',    'Fiction',     6),
(9,  'Atomic Habits',                    'James Clear',           'Non-Fiction', 3),
(10, 'Encyclopedia of World Facts',      'National Geographic',   'Reference',   2);

INSERT IGNORE INTO Members (MemberId, FullName, ContactNo, MemberType) VALUES
(1, 'Juan Dela Cruz',        '09171234567', 'Student'),
(2, 'Maria Santos',          '09181234567', 'Student'),
(3, 'Pedro Reyes',           '09191234567', 'Student'),
(4, 'Ana Garcia',            '09201234567', 'Student'),
(5, 'Dr. Luis Fernandez',    '09211234567', 'Faculty'),
(6, 'Prof. Carla Mendoza',   '09221234567', 'Faculty');

-- Dates are relative to today, so the overdue examples always stay overdue.
-- Student: 7-day loan, 5 pesos/day.  Faculty: 14-day loan, 2 pesos/day.
INSERT IGNORE INTO BorrowRecords
    (RecordId, BookId, MemberId, BorrowDate, DueDate, ReturnDate, Fine) VALUES
-- Currently borrowed, not yet due
(1, 4, 1, DATE_SUB(CURDATE(), INTERVAL 3  DAY), DATE_ADD(CURDATE(), INTERVAL 4 DAY), NULL, 0.00),
(3, 1, 5, DATE_SUB(CURDATE(), INTERVAL 5  DAY), DATE_ADD(CURDATE(), INTERVAL 9 DAY), NULL, 0.00),
-- Currently borrowed and OVERDUE
(2, 3, 2, DATE_SUB(CURDATE(), INTERVAL 10 DAY), DATE_SUB(CURDATE(), INTERVAL 3 DAY), NULL, 0.00),
(4, 6, 3, DATE_SUB(CURDATE(), INTERVAL 12 DAY), DATE_SUB(CURDATE(), INTERVAL 5 DAY), NULL, 0.00),
-- Already returned (one on time, two late with fines)
(5, 8, 1, DATE_SUB(CURDATE(), INTERVAL 30 DAY), DATE_SUB(CURDATE(), INTERVAL 23 DAY), DATE_SUB(CURDATE(), INTERVAL 25 DAY), 0.00),
(6, 2, 4, DATE_SUB(CURDATE(), INTERVAL 20 DAY), DATE_SUB(CURDATE(), INTERVAL 13 DAY), DATE_SUB(CURDATE(), INTERVAL 10 DAY), 15.00),
(7, 5, 6, DATE_SUB(CURDATE(), INTERVAL 40 DAY), DATE_SUB(CURDATE(), INTERVAL 26 DAY), DATE_SUB(CURDATE(), INTERVAL 24 DAY), 4.00);

-- ============================================================
--  4. QUICK CHECKS (run these after importing)
-- ============================================================
-- SELECT * FROM vw_DashboardCounts;     -- expect 10 / 6 / 4 / 2
-- SELECT * FROM vw_BorrowDetails;       -- all 7 records with status
-- SELECT * FROM vw_OverdueItems;        -- 2 overdue items
-- SELECT Username, Role FROM Users;
