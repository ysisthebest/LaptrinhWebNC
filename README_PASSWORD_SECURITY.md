# Password Security Notes

File nay ghi ro phan toi da sua de:

- hash mat khau thay vi luu plaintext
- bo co che "user dang ky dau tien la admin"
- chi ra dung file va dong code lien quan

## 1. Co che hash dang dung

Web nay dang dung `PasswordHasher<ApplicationUser>` cua ASP.NET Core Identity.

Code khoi tao:

- `WebBanDoCongNghe/Controllers/AccountController.cs:18`

```csharp
private static readonly PasswordHasher<ApplicationUser> PasswordHasher = new();
```

Khi dang ky, web khong luu mat khau goc. Mat khau duoc hash bang:

- `WebBanDoCongNghe/Controllers/AccountController.cs:63`

```csharp
user.PasswordHash = PasswordHasher.HashPassword(user, model.Password);
```

Khi dang nhap, web khong so sanh chuoi thuong nua. Web verify hash bang:

- `WebBanDoCongNghe/Controllers/AccountController.cs:99`

```csharp
var verifyResult = PasswordHasher.VerifyHashedPassword(user, user.PasswordHash, model.Password);
```

Khi doi mat khau, web verify mat khau cu va hash lai mat khau moi:

- verify: `WebBanDoCongNghe/Controllers/AccountController.cs:147`
- hash moi: `WebBanDoCongNghe/Controllers/AccountController.cs:154`

Chuoi hash duoc luu trong cot `PasswordHash`. Chuoi nay khong phai mat khau goc; no chua metadata, salt ngau nhien va gia tri hash do ASP.NET Core tao ra.

## 2. Da bo co che "user dau tien la Admin"

Truoc day logic dang ky co cap `Admin` cho tai khoan dau tien.

Sau khi sua, user tu dang ky luon la `Customer`:

- `WebBanDoCongNghe/Controllers/AccountController.cs:53-60`

```csharp
var user = new ApplicationUser
{
    FullName = model.FullName.Trim(),
    UserName = model.UserName.Trim(),
    Email = model.Email.Trim(),
    PasswordHash = string.Empty,
    Role = "Customer",
    IsLocked = false
};
```

Nghia la quyen `Admin` khong con duoc cap qua form dang ky nua. Tai khoan admin phai duoc tao chu dong trong du lieu seed hoac database.

## 3. Du lieu mau SQL da doi sang hash

De tranh tinh trang code moi dung hash nhung tai khoan mau van luu plaintext, toi da doi du lieu seed trong:

- `SQLQuery1.sql:169-189`

Tai khoan admin seed van giu role `Admin`, nhung password da thanh hash:

- `SQLQuery1.sql:170`

Vi du:

```sql
(1, N'admin', N'Nguyễn Quản Trị', N'admin@techzone.vn', N'AQAAAAIAAYagAAAAEHhewobhzjQoB3MKE6X46YptEuNzMMX7YnKQZX90aKES1na8WtZP6c5eSFaSYhBAEw==', N'Admin', 0, '2026-04-01T08:00:00'),
```

## 4. Cac diem code da sua

- `WebBanDoCongNghe/Controllers/AccountController.cs:5`
  - them `using Microsoft.AspNetCore.Identity;`
- `WebBanDoCongNghe/Controllers/AccountController.cs:18`
  - tao `PasswordHasher<ApplicationUser>`
- `WebBanDoCongNghe/Controllers/AccountController.cs:53-68`
  - dang ky user moi: role luon la `Customer`, mat khau duoc hash
- `WebBanDoCongNghe/Controllers/AccountController.cs:91-104`
  - dang nhap: verify hash thay vi so sanh plaintext
- `WebBanDoCongNghe/Controllers/AccountController.cs:147-155`
  - doi mat khau: verify hash cu, hash lai mat khau moi
- `SQLQuery1.sql:169-189`
  - doi seed password sang hash

## 5. Ghi chu demo

Neu chay lai database bang `SQLQuery1.sql`, tai khoan admin seed van dung duoc de demo, nhung khong con ai co the dang ky roi tu dong leo len `Admin` nua.
