targetScope = 'resourceGroup'

param apimServiceName string
param functionResourceGroup string
param functionSubscriptionId string = subscription().subscriptionId
param functionAppName string
@allowed(['test', 'prod'])
param environmentName string
// The shared APIs of this APIM where every service publishes its OpenAPI specification and its health check
param swaggerApiName string = 'swagger-api'
param healthCheckApiName string = 'health-check-api'

resource apim 'Microsoft.ApiManagement/service@2024-05-01' existing = { name: apimServiceName }
resource functionApp 'Microsoft.Web/sites@2024-04-01' existing = {
  name: functionAppName
  scope: resourceGroup(functionSubscriptionId, functionResourceGroup)
}

var apiName = 'production-calendar-${environmentName}'
var keyName = '${apiName}-function-key'
var functionApiUrl = 'https://${functionApp.properties.defaultHostName}/api'
var backendUrl = '${functionApiUrl}/production-calendar'

resource functionKey 'Microsoft.ApiManagement/service/namedValues@2024-05-01' = {
  parent: apim
  name: keyName
  properties: {
    displayName: keyName
    secret: true
    value: listKeys('${functionApp.id}/host/default', '2024-04-01').functionKeys.default
  }
}

resource backend 'Microsoft.ApiManagement/service/backends@2024-05-01' = {
  parent: apim
  name: '${apiName}-backend'
  properties: {
    title: 'Production Calendar (${environmentName})'
    protocol: 'http'
    url: backendUrl
    resourceId: uri(environment().resourceManager, functionApp.id)
  }
}

resource api 'Microsoft.ApiManagement/service/apis@2024-05-01' = {
  parent: apim
  name: apiName
  properties: {
    displayName: 'Production Calendar'
    description: 'Read a calendar day or initialize a complete country calendar.'
    apiType: 'http'
    path: apiName
    protocols: ['https']
    serviceUrl: backendUrl
    subscriptionRequired: true
  }
}

resource product 'Microsoft.ApiManagement/service/products@2024-05-01' = {
  parent: apim
  name: apiName
  properties: {
    displayName: 'Garage Production Calendar'
    description: 'Country production calendar API.'
    state: 'published'
    subscriptionRequired: true
    approvalRequired: true
  }
}

resource productApi 'Microsoft.ApiManagement/service/products/apis@2024-05-01' = {
  parent: product
  name: api.name
}

resource productDevelopers 'Microsoft.ApiManagement/service/products/groups@2024-05-01' = {
  parent: product
  name: 'developers'
}

// Operations and JSON schemas are imported from the deployed release by update-swagger.
resource policy 'Microsoft.ApiManagement/service/apis/policies@2024-05-01' = {
  parent: api
  name: 'policy'
  properties: {
    format: 'rawxml'
    value: replace(replace('''
      <policies>
        <inbound>
          <base />
          <set-backend-service backend-id="__BACKEND_NAME__" />
          <set-header name="x-functions-key" exists-action="override">
            <value>{{__FUNCTION_KEY_NAME__}}</value>
          </set-header>
          <set-query-parameter name="code" exists-action="delete" />
          <set-header name="Ocp-Apim-Subscription-Key" exists-action="delete" />
          <set-query-parameter name="subscription-key" exists-action="delete" />
        </inbound>
        <backend>
          <forward-request timeout="240" />
        </backend>
        <outbound><base /></outbound>
        <on-error><base /></on-error>
      </policies>
      ''', '__BACKEND_NAME__', backend.name), '__FUNCTION_KEY_NAME__', functionKey.properties.displayName)
  }
}

// The specification and the health check are not operations of the calendar API: like the other services,
// the calendar publishes them in the shared Swagger and Health Check APIs, which have their own subscriptions.
// Both operations call routes of the Function App outside 'production-calendar' with the same function key.
var sharedOperationPolicy = '''
  <policies>
    <inbound>
      <base />
      <set-backend-service base-url="__FUNCTION_API_URL__" />
      <rewrite-uri template="__FUNCTION_ROUTE__" copy-unmatched-params="false" />
      <set-header name="x-functions-key" exists-action="override">
        <value>{{__FUNCTION_KEY_NAME__}}</value>
      </set-header>
      <set-query-parameter name="code" exists-action="delete" />
      <set-header name="Ocp-Apim-Subscription-Key" exists-action="delete" />
      <set-query-parameter name="subscription-key" exists-action="delete" />
    </inbound>
    <backend><base /></backend>
    <outbound><base /></outbound>
    <on-error><base /></on-error>
  </policies>
  '''
var sharedOperationPolicyOfFunction = replace(replace(
  sharedOperationPolicy, '__FUNCTION_API_URL__', functionApiUrl), '__FUNCTION_KEY_NAME__', functionKey.properties.displayName)

resource swaggerApi 'Microsoft.ApiManagement/service/apis@2024-05-01' existing = {
  parent: apim
  name: swaggerApiName
}

resource swaggerOperation 'Microsoft.ApiManagement/service/apis/operations@2024-05-01' = {
  parent: swaggerApi
  name: '${apiName}-swagger'
  properties: {
    displayName: 'Production Calendar API Swagger'
    description: 'Returns the OpenAPI 3.0 specification of the Production Calendar API.'
    method: 'GET'
    urlTemplate: '/production-calendar/swagger.json'
    responses: [{ statusCode: 200, description: 'OpenAPI specification.' }]
  }
}

resource swaggerOperationPolicy 'Microsoft.ApiManagement/service/apis/operations/policies@2024-05-01' = {
  parent: swaggerOperation
  name: 'policy'
  properties: {
    format: 'rawxml'
    value: replace(sharedOperationPolicyOfFunction, '__FUNCTION_ROUTE__', '/swagger/swagger.json')
  }
}

resource healthCheckApi 'Microsoft.ApiManagement/service/apis@2024-05-01' existing = {
  parent: apim
  name: healthCheckApiName
}

resource healthCheckOperation 'Microsoft.ApiManagement/service/apis/operations@2024-05-01' = {
  parent: healthCheckApi
  name: '${apiName}-health'
  properties: {
    displayName: 'Production Calendar API health'
    description: 'Checks the Production Calendar application and its access to the calendar table.'
    method: 'GET'
    urlTemplate: '/production-calendar'
    responses: [{ statusCode: 200, description: 'The application and its storage are healthy.' }]
  }
}

resource healthCheckOperationPolicy 'Microsoft.ApiManagement/service/apis/operations/policies@2024-05-01' = {
  parent: healthCheckOperation
  name: 'policy'
  properties: {
    format: 'rawxml'
    value: replace(sharedOperationPolicyOfFunction, '__FUNCTION_ROUTE__', '/health')
  }
}

output apimResourceId string = apim.id
output apiPath string = api.properties.path
