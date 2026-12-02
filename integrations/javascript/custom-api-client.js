
/**
 * Dynamics 365 Customer Service Custom API Client.
 *
 * Provides reusable methods for consuming bound and
 * unbound Dataverse Custom APIs from Model-Driven Apps.
 *
 * Independent educational portfolio project.
 */

var Demo = Demo || {};

Demo.CustomApi = (function () {
    "use strict";

    const CASE_ENTITY = "incident";

    const TYPES = {
        Guid: {
            typeName: "Edm.Guid",
            structuralProperty: 1
        },
        String: {
            typeName: "Edm.String",
            structuralProperty: 1
        },
        Integer: {
            typeName: "Edm.Int32",
            structuralProperty: 1
        },
        DateTime: {
            typeName: "Edm.DateTimeOffset",
            structuralProperty: 1
        },
        Entity: {
            typeName: "mscrm.incident",
            structuralProperty: 5
        }
    };

    /**
     * Normalizes and validates a Dataverse GUID.
     */
    function normalizeGuid(value) {
        const guid = String(value || "")
            .replace(/[{}]/g, "")
            .trim();

        const pattern =
            /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

        if (!pattern.test(guid) ||
            guid === "00000000-0000-0000-0000-000000000000") {
            throw new Error("A valid GUID is required.");
        }

        return guid;
    }

    /**
     * Validates required string parameters.
     */
    function requiredString(value, name) {
        if (typeof value !== "string" ||
            !value.trim()) {
            throw new Error(`${name} is required.`);
        }

        return value.trim();
    }

    /**
     * Creates a bound or unbound action request.
     */
    function buildRequest(
        operationName,
        parameters,
        parameterTypes,
        caseId
    ) {
        const request = { ...parameters };
        const metadata = { ...parameterTypes };

        let boundParameter = null;

        if (caseId !== undefined) {
            boundParameter = "entity";

            request.entity = {
                entityType: CASE_ENTITY,
                id: normalizeGuid(caseId)
            };

            metadata.entity = TYPES.Entity;
        }

        request.getMetadata = function () {
            return {
                boundParameter: boundParameter,
                operationName: operationName,
                operationType: 0,
                parameterTypes: metadata
            };
        };

        return request;
    }

    /**
     * Executes a Dataverse Custom API request.
     */
    async function execute(request) {
        const operation =
            request.getMetadata().operationName;

        try {
            const response =
                await Xrm.WebApi.online.execute(request);

            if (!response.ok) {
                throw new Error(
                    `HTTP ${response.status}: ` +
                    response.statusText
                );
            }

            if (response.status === 204) {
                return null;
            }

            const result = await response.json();

            if (result.Success === false) {
                throw new Error(
                    result.Message ||
                    "Custom API execution failed."
                );
            }

            return result;

        } catch (error) {
            console.error(
                `[Custom API] ${operation}`,
                error
            );

            throw error;
        }
    }

    /**
     * Retrieves case details.
     */
    async function getCaseDetails(caseId) {
        const request = buildRequest(
            "demo_GetCaseDetails",
            {
                CaseId: normalizeGuid(caseId)
            },
            {
                CaseId: TYPES.Guid
            }
        );

        return execute(request);
    }

    /**
     * Creates a customer service case.
     */
    async function createCase(options) {
        const parameters = {
            Title: requiredString(
                options.title, "Title"
            ),
            Description: requiredString(
                options.description, "Description"
            ),
            CustomerId: normalizeGuid(
                options.customerId
            ),
            CustomerType: requiredString(
                options.customerType, "CustomerType"
            ).toLowerCase(),
            SubjectId: normalizeGuid(
                options.subjectId
            ),
            Priority: options.priority ?? 2
        };

        const request = buildRequest(
            "demo_CreateCase",
            parameters,
            {
                Title: TYPES.String,
                Description: TYPES.String,
                CustomerId: TYPES.Guid,
                CustomerType: TYPES.String,
                SubjectId: TYPES.Guid,
                Priority: TYPES.Integer
            }
        );

        return execute(request);
    }

    /**
     * Resolves an active case.
     */
    async function resolveCase(
        caseId,
        subject,
        description
    ) {
        const request = buildRequest(
            "demo_ResolveCase",
            {
                ResolutionSubject: requiredString(
                    subject, "ResolutionSubject"
                ),
                ResolutionDescription: requiredString(
                    description, "ResolutionDescription"
                )
            },
            {
                ResolutionSubject: TYPES.String,
                ResolutionDescription: TYPES.String
            },
            caseId
        );

        return execute(request);
    }

    /**
     * Reopens a resolved case.
     */
    async function reopenCase(caseId, reason) {
        const request = buildRequest(
            "demo_ReopenCase",
            {
                ReopenReason: requiredString(
                    reason, "ReopenReason"
                )
            },
            {
                ReopenReason: TYPES.String
            },
            caseId
        );

        return execute(request);
    }

    /**
     * Assigns a case to a user or team.
     */
    async function assignCase(
        caseId,
        ownerId,
        ownerType,
        reason
    ) {
        const request = buildRequest(
            "demo_AssignCase",
            {
                OwnerId: normalizeGuid(ownerId),
                OwnerType: requiredString(
                    ownerType, "OwnerType"
                ).toLowerCase(),
                AssignmentReason: requiredString(
                    reason, "AssignmentReason"
                )
            },
            {
                OwnerId: TYPES.Guid,
                OwnerType: TYPES.String,
                AssignmentReason: TYPES.String
            },
            caseId
        );

        return execute(request);
    }

    /**
     * Routes a case to a destination queue.
     */
    async function routeCase(
        caseId,
        destinationQueueId,
        reason
    ) {
        const request = buildRequest(
            "demo_RouteCase",
            {
                DestinationQueueId: normalizeGuid(
                    destinationQueueId
                ),
                RoutingReason: requiredString(
                    reason, "RoutingReason"
                )
            },
            {
                DestinationQueueId: TYPES.Guid,
                RoutingReason: TYPES.String
            },
            caseId
        );

        return execute(request);
    }

    /**
     * Validates case resolution requirements.
     */
    async function validateCase(caseId) {
        const request = buildRequest(
            "demo_ValidateCase",
            {},
            {},
            caseId
        );

        return execute(request);
    }

    /**
     * Retrieves paginated customer case history.
     */
    async function getCustomerCaseHistory(options) {
        const parameters = {
            CustomerId: normalizeGuid(
                options.customerId
            ),
            CustomerType: requiredString(
                options.customerType, "CustomerType"
            ).toLowerCase()
        };

        const parameterTypes = {
            CustomerId: TYPES.Guid,
            CustomerType: TYPES.String
        };

        const optionalParameters = [
            ["State", options.state, TYPES.Integer],
            ["Priority", options.priority, TYPES.Integer],
            ["PageNumber", options.pageNumber, TYPES.Integer],
            ["PageSize", options.pageSize, TYPES.Integer],
            ["PagingCookie", options.pagingCookie, TYPES.String],
            ["StartDate", options.startDate, TYPES.DateTime],
            ["EndDate", options.endDate, TYPES.DateTime]
        ];

        optionalParameters.forEach(
            ([name, value, type]) => {
                if (value !== undefined &&
                    value !== null) {
                    parameters[name] = value;
                    parameterTypes[name] = type;
                }
            }
        );

        const request = buildRequest(
            "demo_GetCustomerCaseHistory",
            parameters,
            parameterTypes
        );

        return execute(request);
    }

    // Public API methods.
    return Object.freeze({
        getCaseDetails,
        createCase,
        resolveCase,
        reopenCase,
        assignCase,
        routeCase,
        validateCase,
        getCustomerCaseHistory
    });

})();
