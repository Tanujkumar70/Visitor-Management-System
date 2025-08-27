using System;
using System.Collections.Generic;
using System.Dynamic;

namespace Vms.Helper
{
    public static class DynamicExtensions
    {
        /// <summary>
        /// Gets a property value from a dynamic object (typically an ExpandoObject)
        /// in a case-insensitive manner.
        /// </summary>
        /// <typeparam name="T">The expected type of the property value.</typeparam>
        /// <param name="dynamicObject">The dynamic object (e.g., ExpandoObject) from which to retrieve the property.</param>
        /// <param name="propertyName">The name of the property to retrieve (case-insensitive).</param>
        /// <returns>The property value cast to type T, or default(T) if the property is not found, is null, or cannot be converted.</returns>
        public static T GetValueCaseInsensitive<T>(this object dynamicObject, string propertyName)
        {
            if (dynamicObject == null || string.IsNullOrWhiteSpace(propertyName))
            {
                return default(T);
            }

            // ExpandoObject (which Dapper's 'dynamic' often is) implements IDictionary<string, object>
            if (dynamicObject is IDictionary<string, object> dictionary)
            {
                foreach (var kvp in dictionary)
                {
                    // Perform case-insensitive comparison of the property key
                    if (string.Equals(kvp.Key, propertyName, StringComparison.OrdinalIgnoreCase))
                    {
                        // If the value itself is null, return the default for the type
                        if (kvp.Value == null)
                        {
                            return default(T);
                        }

                        try
                        {
                            // Use Convert.ChangeType for robust type conversion.
                            // This handles conversions like int to double, string to int, etc.
                            // It also correctly handles nullable types (e.g., int? from int).
                            Type targetType = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
                            return (T)Convert.ChangeType(kvp.Value, targetType);
                        }
                        catch (InvalidCastException ex)
                        {
                            //Console.WriteLine($"Warning: Could not cast value '{kvp.Value}' (type {kvp.Value.GetType().Name}) to type {typeof(T).Name} for property '{propertyName}'. Error: {ex.Message}");
                            return default(T);
                        }
                        catch (FormatException ex)
                        {
                            //Console.WriteLine($"Warning: Format error converting value '{kvp.Value}' to type {typeof(T).Name} for property '{propertyName}'. Error: {ex.Message}");
                            return default(T);
                        }
                        catch (OverflowException ex)
                        {
                            //Console.WriteLine($"Warning: Overflow error converting value '{kvp.Value}' to type {typeof(T).Name} for property '{propertyName}'. Error: {ex.Message}");
                            return default(T);
                        }
                    }
                }
            }
            else
            {
                //Console.WriteLine($"Warning: Dynamic object '{dynamicObject.GetType().Name}' is not an IDictionary<string, object>. Cannot perform case-insensitive property access for '{propertyName}'.");
            }

            return default(T); // Property not found
        }
    }

    public class ConstVariable
    {
        public static string KeyToken = "JwtToken";
        public static string userInfo = "userInfo";

        public const string CryptoKey = "oF4q/1+T8H+wJ2eL5mSgQ2BfC9yD6u7a";
        public const string CryptoIV = "oZ+n9x/c2k/v9y/c";
    }
}
