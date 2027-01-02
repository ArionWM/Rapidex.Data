## Table of Contents
- [string](#string)  
- [byte](#byte)  
- [short](#short)  
- [int (int32)](#int-int32)  
- [long (int64)](#long-int64)  
- [double (float)](#double-float)  
- [decimal](#decimal)  
- [datetime](#datetime)  
- [guid](#guid)  
- [bool (boolean, yesno)](#bool-boolean-yesno)  
- [binary (byte[])](#binary-byte)  
- [currency](#currency)  
- [percentage](#percentage)  
- [phone](#phone)  
- [email](#email)  
- [color](#color)  
- [datetimeStartEnd](#datetimestartend)  
- [image](#image)  
- [reference](#reference)  
- [tags](#tags)  
- [text](#text)  
- [json](#json)  
- [vector (float[])](#vector-float)  
- [password](#password)  
- [oneWayPassword](#onewaypassword)  
- [relationOne2N](#relationone2n)  
- [relationN2N](#relationn2n)  
- [enumeration](#enumeration)  
- [url](#url)  
- [date](#date)  
- [time](#time)  
- [timespan (datetimediff)](#timespan-datetimediff)  

- [xml](#xml)  

# Field Types

A *field* can represent a simple column in a database or a more complex structure, such as **one-to-many (1:N)** or **many-to-many (N:N)** relationships.

This approach:

- Simplifies the learning and implementation of **Rapidex** for developers.  
- Makes it easier for users of applications built with **Rapidex** to customize their solutions.

---

## string

A text field with a maximum length of 250 characters.

| | |
|---|---|
| JSON Type | string |
| C# Type | string |
| SQL Type | nvarchar(250) |
| SQLite Type | --- |
| PostgreSQL Type | --- |
| Length | 250 |
| Lazy Loading | No |

---

## byte

An 8-bit integer field.

---

## short

A 16-bit integer field.

---

## int (int32)

A 32-bit integer field.

---

## long (int64)

A 64-bit integer field.

---

## double (float)

A 64-bit floating-point number field.

---

## decimal

A 128-bit decimal number field.

---

## datetime

A date and time field.

| | |
|---|---|
| JSON Type | datetime, datetimeoffset |
| C# Type | DateTimeOffset |
| SQL Type | datetime2 |
| SQLite Type | --- |
| PostgreSQL Type | --- |
| Length | --- |
| Lazy Loading | No |

---

## date

Date-only field.  
_Not yet implemented._

---

## time

Time-of-day field without a date or time zone.

| | |
|---|---|
| JSON Type | time |
| C# Type | TimeOnly |
| SQL Type | time |
| SQLite Type | --- |
| PostgreSQL Type | time |
| Length | --- |
| Lazy Loading | No |

JSON values use a time string such as `"09:00"` or `"09:00:00"`. `00:00:00` is a valid value.

---

## timespan (datetimediff)

Duration field stored as `Int64` ticks.

| | |
|---|---|
| JSON Type | timespan, datetimediff |
| C# Type | TimeSpan |
| SQL Type | bigint |
| SQLite Type | --- |
| PostgreSQL Type | bigint |
| Length | --- |
| Lazy Loading | No |

---

## guid

A GUID field.

---

## bool (boolean, yesno)

A logical value field.

| | |
|---|---|
| JSON Type | bool, boolean, yesno |
| C# Type | bool |
| SQL Type | bit |
| SQLite Type | --- |
| PostgreSQL Type | --- |
| Length | --- |
| Lazy Loading | No |

---

## binary (byte[])

A binary/blob data field.

| | |
|---|---|
| JSON Type | binary, byte[] |
| C# Type | byte[] |
| SQL Type | varbinary(max) |
| SQLite Type | --- |
| PostgreSQL Type | --- |
| Length | Unlimited |
| Lazy Loading | No |

---

## xml

_Not yet implemented._

---

## currency

See: `Currency.cs`  
A currency field. This type automatically adds an extra text field named `<FieldName>Currency` (Eq: For `Price` field, it will add `PriceCurrency` type field) to store the ISO 4217 currency code.

| | |
|---|---|
| JSON Type | currency |
| C# Type | Currency |
| SQL Type | decimal |
| SQLite Type | --- |
| PostgreSQL Type | --- |
| Length | 24,8 |
| Lazy Loading | No |
| Extra Field | Yes: Adds `<FieldName>Currency` |

---

## percentage

Stores percentage values

| | |
|---|---|
| JSON Type | percent |
| C# Type | Percent |
| SQL Type | short |
| SQLite Type | --- |
| PostgreSQL Type | --- |
| Length | 2 |
| Lazy Loading | No |

### Note

This field type is basic `short` type with a different name. For to be distinguishable on the UI side.

---

## phone

See: `Phone.cs`  

| | |
|---|---|
| JSON Type | phone |
| C# Type | Phone |
| SQL Type | nvarchar(20) |
| SQLite Type | --- |
| PostgreSQL Type | --- |
| Length | 20 |
| Lazy Loading | No |

---

## email

See: `Email.cs`  

| | |
|---|---|
| JSON Type | email |
| C# Type | Email |
| SQL Type | nvarchar(200) |
| SQLite Type | --- |
| PostgreSQL Type | --- |
| Length | 200 |
| Lazy Loading | No |

---

## url

_Not yet implemented._

---

## color

Stores a color value as a hex string or color name.  
Custom-defined for UI support (e.g., color picker).

| | |
|---|---|
| JSON Type | color |
| C# Type | Color |
| SQL Type | nvarchar(20) |
| SQLite Type | --- |
| PostgreSQL Type | --- |
| Length | 20 |
| Lazy Loading | No |

---

## datetimeStartEnd

Represents a start and end date/time pair.  

| | |
|---|---|
| JSON Type | datetimeStartEnd |
| C# Type | DatetimeStartEnd |
| SQL Type | Virtual field |
| SQLite Type | --- |
| PostgreSQL Type | --- |
| Length | --- |
| Lazy Loading | No |
| Extra Fields | Yes: Adds `<FieldName>Start` and `<FieldName>End` |

**Note:**  
The `datetimeStartEnd` field is virtual and relies on two underlying fields: `<FieldName>Start` and `<FieldName>End`.
Eg: For `EventPeriod` field, it will add `EventPeriodStart` and `EventPeriodEnd` fields with type `datetime`.

---

## image

A binary blob field for images. 

| | |
|---|---|
| JSON Type | image |
| C# Type | Image |
| SQL Type | varbinary(max) |
| SQLite Type | --- |
| PostgreSQL Type | --- |
| Lazy Loading | Yes |

### Lazy Loading

- Value is stored in a `BlobRecord` entry and not loaded directly with the entity.
- Use `GetContent()` to retrieve the content.

Sample API response:

```json
"FieldName": {
   "value": "<BlobRecordId>",
   "text": "picture",
   "id": "<schemaName>.<OwnerEntityName>.<OwnerEntityId>.<FieldName>"
}
```

> See: abc

---

## reference

A one-to-one reference field.

| | |
|---|---|
| C# Type | Reference<> |
| JSON Type | reference (requires target entity name) |
| SQL Type | int64 |
| SQLite Type | --- |
| PostgreSQL Type | --- |
| Lazy Loading | Yes |

**Note:** Cross-schema usage is not yet implemented.

---

## tags

A tag field, used only with `HasTags` behavior.

| | |
|---|---|
| C# Type | Tags |
| JSON Type | tags |
| SQL Type | string |
| SQLite Type | --- |
| PostgreSQL Type | --- |
| Lazy Loading | No |

---

## text

An unlimited-length text field (blob) with support for different content types (plain text, HTML, Markdown).

| | |
|---|---|
| C# Type | Text |
| JSON Type | text |
| SQL Type | nvarchar(max) |
| SQLite Type | --- |
| PostgreSQL Type | --- |
| Lazy Loading | No |
| Extra Field | Yes: Adds `<FieldName>Type` |

`Type` values:

| Value | Description |
|---|---|
| `null` or `text` | Plain text |
| `html` | HTML content |
| `markdown` | Markdown content |

> See: abc

---

## json

A text field with unlimited length. Practically, there is no difference from `Text` in the UI (for now).

| | |
|---|---|
| C# Type | Json |
| JSON Type | json |
| SQL Type | nvarchar(max) |
| SQLite Type | --- |
| PostgreSQL Type | --- |
| Lazy Loading | No |

---

## vector (float[])

A vector field for numerical data, commonly used for ML or embeddings.

| | |
|---|---|
| JSON Type | vector |
| C# Type | vector |
| SQL Type | vector |
| SQLite Type | --- |
| PostgreSQL Type | --- |
| Length | 1024 |
| Lazy Loading | No |

_Not yet implemented._

### YAML Definition

```yaml
vector:
  type: vector
  length: 1024
```

---

## password

A field for **encrypted data** with two-way encryption (encrypt/decrypt).

| | |
|---|---|
| C# Type | Password |
| JSON Type | password |
| SQL Type | nvarchar(200) |
| SQLite Type | --- |
| PostgreSQL Type | --- |
| Lazy Loading | No |

### Details

- Encrypted information is stored in the `Value` property of `Password` objects.  
- Use `Password.Decrypt()` to decrypt values.  
- During JSON serialization, the actual password is hidden and replaced with `*****`.  
- Encryption uses the schema name and entity ID. Copying encrypted data to another schema/entity will make it **non-decryptable**.

> See: abc

---

## oneWayPassword

A field for **one-way encrypted** (non-reversible) passwords (hash).  
Use `OneWayPassword.IsEqual()` to compare input values.

| | |
|---|---|
| C# Type | OneWayPassword |
| JSON Type | oneWayPassword |
| SQL Type | nvarchar(200) |
| SQLite Type | --- |
| PostgreSQL Type | --- |
| Lazy Loading | No |

### Details

- Stores irreversible encrypted data.  
- JSON serialization masks the content as `*****`.  

> See: abc

---

## relationOne2N

Represents a **One-to-Many** relationship.

| | |
|---|---|
| C# Type | RelationOne2N<DetailEntity> |
| JSON Type | relationOne2N (requires target entity in `reference`) |
| SQL Type | int64 |
| SQLite Type | --- |
| PostgreSQL Type | --- |
| Lazy Loading | Yes |

### Lazy Loading

- For concrete types: Implicit conversion to `DetailEntity[]`. Use `GetContent()` for lazy fetch.
- For dynamic/JSON: Use `ILazy.GetContent()`.

### Example Metadata

A `Parent<ParentEntityName>` field is added to the detail entity (e.g., `ParentInvoice`).

### Data Update

#### Add/Remove Relation

> See: abc

```json
{
  "UpdType": "AddRelation",
  "Relation": "<MasterEntityName>/<FieldName>",
  "MasterId": <master entity Id (can be premature)>,
  "DetailId": <detail entity Id (can be premature)>
}
```

```json
{
  "UpdType": "RemoveRelation",
  "Relation": "<MasterEntityName>/<FieldName>",
  "MasterId": <master entity Id (can't be premature)>,
  "DetailId": <detail entity Id (can't be premature)>
}
```

Example:

```json
{
  "UpdType": "AddRelation",
  "Relation": "Project/Tasks",
  "MasterId": -1000,
  "DetailId": -1001
}
```

```json
{
  "UpdType": "RemoveRelation",
  "Relation": "Project/Tasks",
  "MasterId": 1000,
  "DetailId": 1234
}
```

---

## relationN2N

Represents a **Many-to-Many** relationship.

| | |
|---|---|
| C# Type | RelationN2N<OtherEntity> |
| JSON Type | relationN2N (requires target entity in `reference`) |
| SQL Type | Stored on a junction table (no column on the source entity table) |
| SQLite Type | --- |
| PostgreSQL Type | Stored on a junction table (no column on the source entity table) |
| Lazy Loading | Yes |

### Lazy Loading

- For concrete types: Implicit conversion to `OtherEntity[]`. Use `GetContent()` for lazy fetch.
- For dynamic/JSON: Use `ILazy.GetContent()`.

### Junction table

Each source entity that declares at least one `relationN2N` field gets one junction entity named `{SourceEntityName}Junction`. The junction entity uses the same table prefix as the source entity.

All `relationN2N` fields of that source entity share this junction table. Each field owns its own column pair:

| Column | Name |
|---|---|
| Source | `{PropertyName}_{SourceEntityName}` |
| Target | `{PropertyName}_{TargetEntityName}` |

Example: `Person.Roles` targeting `Role`

| Item | Value |
|---|---|
| Junction entity | `PersonJunction` |
| Source column | `Roles_Person` |
| Target column | `Roles_Role` |

If the same source entity also has `Person.PrimaryRoles` targeting `Role`, that field uses `PrimaryRoles_Person` and `PrimaryRoles_Role` on the same `PersonJunction` table.

When the source and target entity are the same and the generated column names would collide, the target column receives a `Target` suffix. Example: `Person.Friends` targeting `Person` uses `Friends_Person` and `Friends_PersonTarget`.

The relation is stored from the source field toward the target. Adding a link on `Person.Roles` writes a `PersonJunction` row. A `Role` field such as `Role.People` uses its own `RoleJunction` table and its own column pair.

Schema apply for the source entity also creates or updates the junction table.

### Metadata

```json
{
  "name": "Roles",
  "type": "relationN2N",
  "reference": "Role"
}
```

```csharp
public class Person : DbConcreteEntityBase
{
    public RelationN2N<Role> Roles { get; set; }
}
```

Definition data for the field includes `junction` with the generated junction entity name.

### Usage

```csharp
person.Roles.Add(role);
person.Save();

Role[] roles = person.Roles.GetContent();

person.Roles.Remove(role);
person.Save();
```

Queries can filter through the junction with `Related`, `ReleatedN2N`, `ExistsN2N`, or LINQ `Any()`. See [Querying Data](QueryingData.md) and [Filter Syntax](Filtering.md).

---

## enumeration

| | |
|---|---|
| C# Type | Enumeration<T> (T: C# Enum) |
| JSON Type | enum (requires entity name for values) |
| SQL Type | int32 |
| SQLite Type | --- |
| PostgreSQL Type | --- |
| Lazy Loading | No |

### Details

- Enum values are stored in the database as entities matching the C# enum name.  
- JSON serialization is not yet implemented.



