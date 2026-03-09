using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Activities.Expressions;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Services.Description;

namespace ASG.Plugin_CreateLotAllocation
{
    public class PluginClass : Plugin
    {
        private readonly string _unsecureConfig;
        private readonly string _secureConfig;
        private LocalPluginContext localPlContext;
        Entity lotAllocation = new Entity();
        Guid idLotAllocation;

        // the secure configuration is, normally, never used but added for good practice as it is a common requirement for plugins to have both configurations available 
        public PluginClass(string unsecureConfig, string secureConfig) : base(typeof(PluginClass))
        {
            base.RegisteredEvents.Add(new Tuple<int, string, string, Action<LocalPluginContext>>(40, "Create", "asg_lotallocation", new Action<LocalPluginContext>(CreateLotAllocationActionPostCreate)));
            this.RegisteredEvents.Add(new Tuple<int, string, string, Action<LocalPluginContext>>(40, "Update", "asg_lotallocation", new Action<LocalPluginContext>(UpdateLotAllocationActionPostCreate)));

            _unsecureConfig = unsecureConfig;
            _secureConfig = secureConfig;
        }

        protected void CreateLotAllocationActionPostCreate(LocalPluginContext localContext)
        {
            try
            {
                localContext.Tracing.Trace("Entered CreateLotAllocationActionPostCreate method.");

                localPlContext = localContext;

                if (localPlContext.Target != null)
                {
                    idLotAllocation = localPlContext.Target.Id;
                    //asg_lotidnumber - string

                    //localPlContext.PostImage = (Entity)localPlContext.Context.PostEntityImages["PostImage"];

                    if (localPlContext.PostImage != null)
                    {
                        lotAllocation = localPlContext.Service.Retrieve("asg_lotallocation", idLotAllocation, new ColumnSet("asg_calculatedvolume"));

                        Calculated();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new InvalidPluginExecutionException(ex.ToString());
            }
            
        }
        protected void UpdateLotAllocationActionPostCreate(LocalPluginContext localContext)
        {
            try
            {
                localContext.Tracing.Trace("Entered UpdateLotAllocationActionPostCreate method.");
                                
                localPlContext = localContext;

                if (localPlContext.Target != null)
                {
                    Guid idlot = localPlContext.Target.Id;
                    //asg_lotidnumber - string

                    //postImageLot = (Entity)_context.PostEntityImages["PostImage"];

                    if (localPlContext.PostImage != null)
                    {
                        lotAllocation = localPlContext.Service.Retrieve("asg_lotallocation", localPlContext.Target.Id, new ColumnSet("asg_calculatedvolume"));

                        Calculated();
                    }

                }
            }
            catch (Exception ex)
            {
                throw new InvalidPluginExecutionException(ex.ToString());
            }
            
        }
        protected EntityCollection GetConversion(Guid unitofmeasureid)
        {
            string fetchXmlDetail;
            EntityCollection results;
            
            fetchXmlDetail = string.Format(@"<fetch distinct='true'>
                                               <entity name='asg_weightconversion'>
                                                    <attribute name = 'asg_pieces'/>
                                                    <attribute name = 'asg_tons'/>
                                                    <attribute name = 'asg_uomid'/>
                                                    <attribute name = 'asg_weightconversionid'/>
                                                    <attribute name = 'asg_name'/>
                                                    <attribute name = 'asg_productid'/>
                                                    <link-entity name = 'asg_unitofmeasure' from = 'asg_unitofmeasureid' to = 'asg_unitofmeasureid' link-type = 'inner' alias = 'UM' >
                                                      <attribute name = 'asg_name'/>
                                                      <attribute name = 'asg_unitofmeasureid'/>
                                                      <filter>
                                                        <condition attribute = 'asg_unitofmeasureid' operator= 'eq' value = '{0}'/>
                                                      </filter>
                                                    </link-entity>
                                                  </entity>
                                            </fetch>", unitofmeasureid);
            localPlContext.Tracing.Trace(string.Format("GetFetchDetail: {0}", fetchXmlDetail));
            results = localPlContext.Service.RetrieveMultiple(new FetchExpression(fetchXmlDetail));

            return results;
        }
        protected void Calculated()
        {
            if (localPlContext.PostImage.Contains("asg_unitofmeasureid") && localPlContext.PostImage.Contains("asg_quantity"))
            {

                //asg_unitofmeasure
                //var weightconversion = _service.Retrieve("asg_weightconversion", lot.GetAttributeValue<EntityReference>("asg_unitofmeasureid").Id, new ColumnSet("asg_name", "asg_tons", "asg_pieces"));
                Entity weightconversion;
                if (localPlContext.PostImage.GetAttributeValue<EntityReference>("asg_unitofmeasureid").Name.Equals("Hectare"))
                {
                    weightconversion = GetConversion(localPlContext.PostImage.GetAttributeValue<EntityReference>("asg_unitofmeasureid").Id).Entities.Where(s => s.GetAttributeValue<EntityReference>("asg_productid").Id.Equals(localPlContext.PostImage.GetAttributeValue<EntityReference>("asg_producttypeid").Id)).SingleOrDefault();
                }
                else
                    weightconversion = GetConversion(localPlContext.PostImage.GetAttributeValue<EntityReference>("asg_unitofmeasureid").Id).Entities.SingleOrDefault();
                Int32 result = 0;

                if (weightconversion != null)
                {
                    if (weightconversion.Contains("asg_tons"))
                    {
                        result = weightconversion.GetAttributeValue<int>("asg_tons") * localPlContext.PostImage.GetAttributeValue<int>("asg_quantity");
                        lotAllocation.Attributes["asg_calculatedvolume"] = Convert.ToDecimal(result);
                        lotAllocation.Attributes["asg_allocationvolume"] = Convert.ToDecimal(result);
                    }
                    else if (weightconversion.Contains("asg_pieces"))
                    {
                        result = weightconversion.GetAttributeValue<int>("asg_pieces") * localPlContext.PostImage.GetAttributeValue<int>("asg_quantity");
                        lotAllocation.Attributes["asg_calculatedvolume"] = Convert.ToDecimal(result);
                        lotAllocation.Attributes["asg_allocationvolume"] = Convert.ToDecimal(result);
                    }
                    localPlContext.Service.Update(lotAllocation);
                }

            }
        }





    }
}
