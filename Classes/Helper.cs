using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using System.Xml.Serialization;

namespace ASG.Plugin_CreateLotAllocation
{
    internal class Helper
    {
        // these must be secured somehow (?)
        //private readonly byte[] key = new byte[8] { 65, 76, 69, 77, 65, 78, 83, 79 }; // to be changed - future implementation
        //private readonly byte[] iv = new byte[8] { 70, 84, 87, 65, 82, 69, 71, 82 };
        // AES-128 requires a 16-byte Key (can be 16, 24, or 32 bytes for AES-128, AES-192, or AES-256 respectively)
        private static readonly byte[] key = new byte[16] { 65, 76, 69, 77, 65, 78, 83, 79, 65, 76, 69, 77, 65, 78, 83, 79 };
        // AES-128 requires a 16-byte IV 
        private static readonly byte[] iv = new byte[16] { 70, 84, 87, 65, 82, 69, 71, 82, 70, 84, 87, 65, 82, 69, 71, 82 };

        public string Decrypt(string encryptedText)
        {
            byte[] inputBuffer;
            byte[] outputBuffer;
            Aes algorithm;
            ICryptoTransform decryptor;

            if (string.IsNullOrWhiteSpace(encryptedText))
                throw new ArgumentNullException(nameof(encryptedText));

            // if the string to decrypt is too long, it will throw an exception, so it is better to check it beforehand and avoid the exception handling overhead
            if (Encoding.UTF8.GetByteCount(encryptedText) > 3500) // the maximum length of the string to decrypt is set to 3500 bytes, which is a reasonable limit for most use cases, but it can be adjusted as needed
                throw new ArgumentException("The input string is too long to decrypt.", nameof(encryptedText));

            using (algorithm = Aes.Create())
            {
                algorithm.Key = key; // Use 128, 192, or 256-bit key
                algorithm.IV = iv;   // Use 128-bit IV for AES

                using (decryptor = algorithm.CreateDecryptor())
                {
                    inputBuffer = Convert.FromBase64String(encryptedText);
                    outputBuffer = decryptor.TransformFinalBlock(inputBuffer, 0, inputBuffer.Length);

                    return Encoding.UTF8.GetString(outputBuffer);
                }
            }
        }

        public string Encrypt(string plainText)
        {
            byte[] inputBuffer;
            byte[] outputBuffer;
            Aes algorithm;
            ICryptoTransform encryptor;

            if (string.IsNullOrWhiteSpace(plainText))
                throw new ArgumentNullException(nameof(plainText));

            // if the string to encrypt is too long, it will throw an exception, so it is better to check it beforehand and avoid the exception handling overhead
            if (Encoding.UTF8.GetByteCount(plainText) > 2500) // the maximum length of the string to encrypt is set to 2500 bytes, which is a reasonable limit for most use cases, but it can be adjusted as needed
                throw new ArgumentException("The input string is too long to encrypt.", nameof(plainText));

            using (algorithm = Aes.Create())
            {
                algorithm.Key = key;
                algorithm.IV = iv;

                using (encryptor = algorithm.CreateEncryptor())
                {
                    inputBuffer = Encoding.UTF8.GetBytes(plainText);
                    outputBuffer = encryptor.TransformFinalBlock(inputBuffer, 0, inputBuffer.Length);

                    return Convert.ToBase64String(outputBuffer);
                }
            }
        }

        // cannot use System.Text.Json or Newtonsoft.Json due to .NET Framework 4.6.2 target, so using DataContractJsonSerializer instead
        // it is not that System.Text.Json would not work, but it is not present in the Dynamic CRM environment, so it would require additional assembly management 
        public T DeserializeJson<T>(string jsonToDeserialize)
        {
            DataContractJsonSerializer serializer;
            DataContractJsonSerializerSettings settings;
            MemoryStream ms;

            if (string.IsNullOrWhiteSpace(jsonToDeserialize))
                throw new ArgumentNullException(nameof(jsonToDeserialize));

            // Define the date format settings
            settings = new DataContractJsonSerializerSettings
            {
                DateTimeFormat = new System.Runtime.Serialization.DateTimeFormat("yyyy-MM-ddTHH:mm:ss")
            };

            serializer = new DataContractJsonSerializer(typeof(T), settings);

            using (ms = new MemoryStream(Encoding.UTF8.GetBytes(jsonToDeserialize)))
            {
                return (T)serializer.ReadObject(ms);
            }
        }

        public string SerializeJson<T>(T jsonToSerialize)
        {
            DataContractJsonSerializer serializer;
            DataContractJsonSerializerSettings settings;
            MemoryStream ms;

            if (jsonToSerialize == null)
                throw new ArgumentNullException(nameof(jsonToSerialize));

            // Define the date format settings for symmetry
            settings = new DataContractJsonSerializerSettings
            {
                DateTimeFormat = new System.Runtime.Serialization.DateTimeFormat("yyyy-MM-ddTHH:mm:ss")
            };

            serializer = new DataContractJsonSerializer(typeof(T), settings);

            using (ms = new MemoryStream())
            {
                serializer.WriteObject(ms, jsonToSerialize);

                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public T DeserializeXml<T>(string xmlToDeserialize)
        {
            XmlSerializer serializer;
            StringReader reader;
            object deserializedObject;

            if (string.IsNullOrWhiteSpace(xmlToDeserialize))
                throw new ArgumentNullException(nameof(xmlToDeserialize));

            serializer = new XmlSerializer(typeof(T));

            using (reader = new StringReader(xmlToDeserialize))
                deserializedObject = serializer.Deserialize(reader);

            if (deserializedObject == null)
                throw new InvalidOperationException("Deserialization resulted in a null object.");

            return (T)deserializedObject;
        }

        // the class model to serialize normally does not need to be decorated with XmlRoot or XmlElement attributes,
        // but if the XML structure needs to be customized, those attributes can be used in the class definition
        // example:
        // for the class or root element:
        // [XmlRoot("XmlRootElementName", Namespace = "RequiredNamespace", IsNullable = false)]
        // or
        // [XmlRoot(ElementName = "XmlRootElementName", Namespace = "RequiredNamespace", IsNullable = false)]
        // for the properties or child elements:
        // [XmlElement("XmlElementName", Namespace = "RequiredNamespace", IsNullable = false)]
        // or 
        // [XmlElement(ElementName = "XmlElementName", Namespace = "RequiredNamespace", IsNullable = false)]
        // for attributes:
        // [XmlAttribute("XmlAttributeName", Namespace = "RequiredNamespace")]
        // or
        // [XmlAttribute(AttributeName = "XmlAttributeName", Namespace = "RequiredNamespace")]
        public string SerializeXml<T>(T objectToSerialize)
        {
            XmlSerializer serializer;
            StringWriter writer;

            if (objectToSerialize == null)
                throw new ArgumentNullException(nameof(objectToSerialize));

            serializer = new XmlSerializer(typeof(T));

            using (writer = new StringWriter())
            {
                serializer.Serialize(writer, objectToSerialize);
                return writer.ToString();
            }
        }

        public EntityCollection RetrieveMultipleAll(string fetchXmlQuery, IOrganizationService crmService)
        {
            EntityCollection result;
            EntityCollection results;

            bool moreRecords;
            int pageNumber;
            string pagingCookie;

            XDocument xmlQuery;

            if (string.IsNullOrWhiteSpace(fetchXmlQuery))
                throw new ArgumentNullException(nameof(fetchXmlQuery));
            if (crmService == null)
                throw new ArgumentNullException(nameof(crmService));

            results = new EntityCollection();

            pageNumber = 1;
            pagingCookie = null;
            moreRecords = true;

            // can be done here because SetAttributeValue adds, updates or removes the attribute, so it will work for the first iteration as well when there is no "page" attribute in the original fetchXmlQuery
            xmlQuery = XDocument.Parse(fetchXmlQuery);

            while (moreRecords)
            {
                xmlQuery.Root.SetAttributeValue("page", pageNumber);
                xmlQuery.Root.SetAttributeValue("paging-cookie", pagingCookie);

                // retrieve all records for the current entity
                result = crmService.RetrieveMultiple(new FetchExpression(xmlQuery.ToString(SaveOptions.DisableFormatting)));

                // althought not necessarelly used, set the EntityName 
                if (results.EntityName == null && !string.IsNullOrEmpty(result.EntityName))
                    results.EntityName = result.EntityName;

                results.Entities.AddRange(result.Entities);

                moreRecords = result.MoreRecords;
                pagingCookie = result.PagingCookie;
                pageNumber++;
            }

            return results;
        }

        public EntityCollection RetrieveMultipleAll(QueryExpression queryExpression, IOrganizationService crmService)
        {
            EntityCollection result;
            EntityCollection results;

            bool moreRecords;
            int pageNumber;
            string pagingCookie;

            if (queryExpression == null)
                throw new ArgumentNullException(nameof(queryExpression));
            if (crmService == null)
                throw new ArgumentNullException(nameof(crmService));

            results = new EntityCollection();

            pageNumber = 1;
            pagingCookie = null;
            moreRecords = true;

            // initialize PageInfo to avoid null reference
            if (queryExpression.PageInfo == null)
                queryExpression.PageInfo = new PagingInfo();

            while (moreRecords)
            {
                queryExpression.PageInfo.PageNumber = pageNumber;
                queryExpression.PageInfo.PagingCookie = pagingCookie;

                // Execute the query
                result = crmService.RetrieveMultiple(queryExpression);

                // Set the entity name for the result collection if not already set
                if (results.EntityName == null && !string.IsNullOrEmpty(result.EntityName))
                    results.EntityName = result.EntityName;

                results.Entities.AddRange(result.Entities);

                moreRecords = result.MoreRecords;
                pagingCookie = result.PagingCookie;
                pageNumber++;
            }

            return results;
        }

        public string GetEnvironmentVariableValue(string environmentVariableName, IOrganizationService crmService)
        {
            QueryExpression queryExpression;
            EntityCollection entityCollection;

            if (string.IsNullOrWhiteSpace(environmentVariableName))
                throw new ArgumentNullException(nameof(environmentVariableName));
            if (crmService == null)
                throw new ArgumentNullException(nameof(crmService));

            queryExpression = new QueryExpression("environmentvariabledefinition");

            queryExpression.TopCount = 1;
            queryExpression.ColumnSet = new ColumnSet("defaultvalue");
            queryExpression.Criteria.AddCondition("schemaname", ConditionOperator.Equal, environmentVariableName);

            entityCollection = crmService.RetrieveMultiple(queryExpression);

            if (entityCollection.Entities.Count == 0)
                throw new InvalidPluginExecutionException(string.Format("Environment variable with the name '{0}' was not found.", environmentVariableName));

            return entityCollection.Entities[0].GetAttributeValue<string>("defaultvalue");
        }
    }
}
