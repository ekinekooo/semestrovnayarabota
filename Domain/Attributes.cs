namespace Domain;

[AttributeUsage(AttributeTargets.Class)] public class TableAttribute : Attribute { public string Name; public TableAttribute(string n) { Name = n; } }
[AttributeUsage(AttributeTargets.Property)] public class ColumnAttribute : Attribute { public string Name; public ColumnAttribute(string n) { Name = n; } }
[AttributeUsage(AttributeTargets.Property)] public class KeyAttribute : Attribute { }
