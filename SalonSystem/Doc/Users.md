# Users of the Salon System

The system has two kinds of user: **Admin** and **Staff (cashier)**.

There are **no built-in usernames or passwords**. A new installation has no users at all, so no
copy of the program ever runs with a password that someone else already knows. You create both
accounts yourself, as described below, and you choose their passwords.

## 1. The admin (Bilal)

Created the first time the program is started.

1. Start `SalonSystem.exe`. Because the database has no users yet, it shows
   **"First time here: create the admin account."**
2. Fill in:
   - **Your name**: for example `Bilal`. Shown in the side bar and on receipts.
   - **Username**: for example `admin`.
   - **Password**: at least 8 characters.
3. Click **Create account**. You are logged in as the admin.

This screen appears only once. After the first admin exists, it never shows again.

## 2. The staff user (cashier)

Created by the admin, inside the program.

1. Log in as the admin.
2. Open **Users** in the side bar and click **+ Add user**.
3. Fill in:
   - **Name**: the cashier's name, for example `Maya`.
   - **Username**: for example `cashier`.
   - **Password**: at least 8 characters.
   - **Role**: `Staff`.
4. Click **Save**. The cashier can now log in with that username and password.

Repeat this for every cashier, so each one has their own login and the activity log shows who did what.

## What each role can do

| | Admin | Staff (cashier) |
|---|---|---|
| Reservations, checkout, receipts, clients | Yes | Yes |
| Look at stylists, services and products | Yes | Yes |
| Change stylists, services, products and prices | Yes | No |
| See costs and commissions | Yes | No |
| Daily and monthly money reports | Yes | No |
| Complaints from the website | Yes | No |
| Users (add, change, disable) | Yes | No |
| Activity log | Yes | No |

## Rules

- **Username**: 3 or more characters; English letters, numbers, dots and dashes. Each one is unique.
- **Password**: 8 characters or more.
- **Wrong password 5 times**: that user is locked for 15 minutes.
- **Changing a password or disabling a user** logs that user out everywhere at once.
- The admin cannot disable or demote their own account.

## Forgotten passwords

- **A cashier forgot theirs**: the admin opens **Users**, clicks **Edit** on that user, types a new
  password and saves.
- **The admin forgot theirs**: another admin can reset it the same way. There is no other way back in,
  so **create a second admin account** on the first day (Users > + Add user > Role `Admin`) and keep
  its password somewhere safe.

## Keeping the passwords

Passwords are not written in this file on purpose: this folder is part of the project and is copied
with it. Keep them in a password manager or on paper in a safe place.

| Account | Username | Where the password is kept |
|---|---|---|
| Admin | | |
| Spare admin | | |
| Cashier | | |
