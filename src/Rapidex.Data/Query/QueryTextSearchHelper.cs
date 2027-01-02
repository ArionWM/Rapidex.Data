using System;
using System.Collections.Generic;

namespace Rapidex.Data.Query
{
    /// <summary>
    /// Selects persisted string-like fields used by entity-wide All / Like search.
    /// </summary>
    internal static class QueryTextSearchHelper
    {
        public static bool IsSearchableTextField(IDbFieldMetadata fm)
        {
            fm.NotNull();
            if (!fm.IsPersisted || fm.Invisible)
                return false;
            if (fm.Type == typeof(Password) || fm.Type == typeof(OneWayPassword))
                return false;
            switch (fm.TypeName?.ToLowerInvariant())
            {
                case "password":
                case "onewaypassword":
                    return false;
            }
            switch (fm.DbType)
            {
                case DbFieldType.String:
                case DbFieldType.AnsiString:
                case DbFieldType.StringFixedLength:
                case DbFieldType.AnsiStringFixedLength:
                    return true;
                default:
                    return fm.BaseType == TypeHelper.Type_String;
            }
        }

        public static IDbFieldMetadata[] GetSearchableTextFields(IDbEntityMetadata em)
        {
            em.NotNull();
            List<IDbFieldMetadata> fields = new List<IDbFieldMetadata>();
            foreach (IDbFieldMetadata fm in em.Fields.Values)
            {
                if (QueryTextSearchHelper.IsSearchableTextField(fm))
                    fields.Add(fm);
            }
            return fields.ToArray();
        }
    }
}
