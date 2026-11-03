CREATE DATABASE IF NOT EXISTS expense_classifier
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_0900_ai_ci;

CREATE USER IF NOT EXISTS 'expense_app'@'localhost' IDENTIFIED BY 'expense_app';

GRANT ALL PRIVILEGES ON expense_classifier.* TO 'expense_app'@'localhost';

FLUSH PRIVILEGES;
