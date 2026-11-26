export interface ApiHealthResponse {
  service: string;
  runtime: string;
  status: string;
  utcTimestamp: string;
}

export interface CreateUpdateJobRequest {
  customerCode: string;
  customerName: string;
  environmentName: string;
  environmentType: 'Production' | 'NonProduction';
  customerClassification: 'Unknown' | 'ELite' | 'ManagedServices' | 'Other';
  ticketNumber: string;
  requestedQuarter: string;
  studioUrl: string;
  expectedRegionCount: number | null;
}

export interface UpdateJobSummary {
  id: string;
  jobReferenceNumber: string;
  customerName: string;
  customerCode: string;
  environmentType: string;
  customerClassification: string;
  ticketNumber: string;
  requestedQuarter: string;
  studioUrl: string;
  expectedRegionCount?: number;
  status: string;
  statusReason?: string;
  createdAtUtc: string;
  createdBy: string;
}

export interface UploadedDocumentSummary {
  id: string;
  category: string;
  fileName: string;
  fileSizeBytes: number;
  sha256Hash: string;
  scanStatus: string;
  isOriginalImmutable: boolean;
  uploadedAtUtc: string;
}

export interface DataValidationRule {
  rangeAddress: string;
  validationType: string;
  formulaOrValues?: string;
}

export interface WorksheetSchema {
  name: string;
  visibility: string;
  usedRows: number;
  usedColumns: number;
  headerRowNumber?: number;
  headers: string[];
  formulaCount: number;
  dataValidations: DataValidationRule[];
}

export interface TrackerWorkbookSchema {
  fileName: string;
  worksheetCount: number;
  worksheets: WorksheetSchema[];
}

export interface JobDocumentsOverview {
  updateJobId: string;
  tickets: UploadedDocumentSummary[];
  tracker?: UploadedDocumentSummary;
  regionInstruction?: UploadedDocumentSummary;
  trackerSchema?: TrackerWorkbookSchema;
}

export interface PreviewCell {
  columnLetter: string;
  cellAddress: string;
  displayValue: string;
  hasFormula: boolean;
  formulaText?: string;
}

export interface PreviewRow {
  rowNumber: number;
  cells: PreviewCell[];
}

export interface WorksheetPreview {
  worksheetName: string;
  visibility: string;
  totalRows: number;
  totalColumns: number;
  isTruncated: boolean;
  headers: string[];
  dataValidations: DataValidationRule[];
  rows: PreviewRow[];
}

export interface ExtractedTicketField {
  id: string;
  updateJobId: string;
  sourceTicketDocumentId?: string;
  sourceFileName?: string;
  fieldName: string;
  extractedValue?: string;
  confirmedValue?: string;
  sourceEvidenceSnippet?: string;
  sourcePageOrLocation?: string;
  hasConflict: boolean;
  requiresReview: boolean;
  isConfirmed: boolean;
  confirmedBy?: string;
  confirmedAtUtc?: string;
}

export interface TicketAnalysisSummary {
  updateJobId: string;
  jobStatus: string;
  totalFields: number;
  conflictCount: number;
  reviewRequiredCount: number;
  fields: ExtractedTicketField[];
}

export interface PendingApproval {
  id: string;
  updateJobId: string;
  approvalType: string;
  promptTitle: string;
  promptMessage: string;
  requestedBy: string;
  requestedAtUtc: string;
  decision: string;
  decidedBy?: string;
  decidedAtUtc?: string;
  employeeRemarks?: string;
  relatedStudioRecord?: string;
}

export interface JobSummaryReport {
  updateJobId: string;
  jobReferenceNumber: string;
  customerName: string;
  customerCode: string;
  environmentType: string;
  customerClassification: string;
  ticketNumber: string;
  requestedQuarter: string;
  studioUrl: string;
  jobStatus: string;
  statusReason?: string;
  createdAtUtc: string;
  completedAtUtc?: string;
  hasCompletedTrackerCopy: boolean;
  completedTrackerFileName?: string;
}

export interface RegionCompletionReportRow {
  regionOrCategory: string;
  category: string;
  backupVerified: boolean;
  subformatProgress: string;
  ruleGroupProgress: string;
  notes: string;
}

export interface PendingBlockedItem {
  sourceArea: string;
  itemName: string;
  status: string;
  reason: string;
}

export interface EvidenceIndexItem {
  id: string;
  evidenceType: string;
  regionCode?: string;
  relatedRecordName?: string;
  fileName: string;
  contentType: string;
  fileSizeBytes: number;
  sha256Hash: string;
  isSecretMasked: boolean;
  capturedAtUtc: string;
}

export interface AuditHistoryItem {
  id: string;
  correlationId: string;
  eventType: string;
  actorIdentity: string;
  entityName: string;
  entityId?: string;
  summary: string;
  occurredAtUtc: string;
}

export interface JobReportPackage {
  jobSummary: JobSummaryReport;
  regionReport: RegionCompletionReportRow[];
  subformatReport: SubformatRecordDto[];
  ruleGroupReport: RuleGroupRecordDto[];
  pendingAndBlockedItems: PendingBlockedItem[];
  evidenceIndex: EvidenceIndexItem[];
  auditHistory: AuditHistoryItem[];
}

export interface WorkflowNotification {
  updateJobId: string;
  jobReferenceNumber: string;
  eventType: string;
  status: string;
  message: string;
  requiresEmployeeAction: boolean;
  occurredAtUtc: string;
}

export interface StudioUrlValidationResult {
  isAllowed: boolean;
  normalizedUrl?: string;
  rejectionReason?: string;
}

export interface StudioSessionStatus {
  id: string;
  updateJobId: string;
  targetStudioUrl: string;
  sessionState: string;
  mfaRequired: boolean;
  mfaPromptedAtUtc?: string;
  mfaCompletedAtUtc?: string;
  startedAtUtc: string;
  endedAtUtc?: string;
  terminationReason?: string;
  jobStatus: string;
}

export interface StudioVersionCheckDto {
  detectedVersion?: string;
  detectedPatch?: string;
  expectedVersion?: string;
  status: string;
  details?: string;
}

export interface ChemAdvisorCheckDto {
  detectedQuarterRelease?: string;
  ticketTargetQuarter?: string;
  status: string;
  details?: string;
}

export interface RegionDiscoveryDto {
  id: string;
  sourceScreen: string;
  regionCodeOrName: string;
  category: string;
  isJapan: boolean;
  isIncludedInStandardResync: boolean;
  isConfirmedByEmployee: boolean;
  notes?: string;
}

export interface PreCheckItemDto {
  id: string;
  checkCategory: string;
  checkName: string;
  expectedValue?: string;
  detectedValue?: string;
  status: string;
  requiresEmployeeAction: boolean;
  remarks?: string;
}

export interface PreCheckSummary {
  updateJobId: string;
  jobStatus: string;
  studioVersion?: StudioVersionCheckDto;
  chemAdvisor?: ChemAdvisorCheckDto;
  expectedRegionCount?: number;
  detectedGeographicalRegionCount: number;
  hasRegionMismatch: boolean;
  japanStatus: string;
  transportationStatus: string;
  pcnStatus: string;
  pcnDetectedForDeferral: boolean;
  discoveredRegions: RegionDiscoveryDto[];
  checks: PreCheckItemDto[];
  requiresEmployeeApproval: boolean;
}

export interface BackupSopPolicy {
  backupCode: string;
  descriptionPrefix: string;
  dateFormat: string;
  sourceTemplateName: string;
}

export interface BackupRecordDto {
  id: string;
  regionCode: string;
  backupCode: string;
  backupDescription: string;
  sourceTemplateName: string;
  isVerifiedInStudio: boolean;
  completionResult: string;
  backedUpAtUtc?: string;
  evidenceFileId?: string;
}

export interface BackupSummary {
  updateJobId: string;
  jobStatus: string;
  configuredPolicy?: BackupSopPolicy;
  applicableRegions: string[];
  backups: BackupRecordDto[];
  allApplicableRegionsVerified: boolean;
}

export interface SubformatRecordDto {
  id: string;
  regionCode: string;
  itemType: string;
  itemDescription: string;
  executionOrder: number;
  initialAction?: string;
  actionAfterForceResync?: string;
  importStatus?: string;
  finalAction?: string;
  isPresentInStudio: boolean;
  isDeferredForRuleGroup: boolean;
  stepStatus: string;
}

export interface SubformatResyncSummary {
  updateJobId: string;
  jobStatus: string;
  standardRegions: string[];
  activeRegion?: string;
  records: SubformatRecordDto[];
  deferredPcnRecords: SubformatRecordDto[];
  allStandardRegionsCompleted: boolean;
}

export interface RuleGroupRecordDto {
  id: string;
  regionOrCategoryName: string;
  category: string;
  ruleGroupName: string;
  executionOrder: number;
  initialAction?: string;
  actionAfterForceResync?: string;
  importStatus?: string;
  finalAction?: string;
  stepStatus: string;
}

export interface RuleGroupResyncSummary {
  updateJobId: string;
  jobStatus: string;
  orderedRegionsAndCategories: string[];
  activeRegionOrCategory?: string;
  hasPcnOrderConflict: boolean;
  pcnConflictMessage?: string;
  deferredPcnSubformatsReadyForPcnStep: boolean;
  records: RuleGroupRecordDto[];
  allCompleted: boolean;
}

export interface JapanWorkflowStatus {
  updateJobId: string;
  jobStatus: string;
  japanDetectedInStudio: boolean;
  detectedJapanEntries: string[];
  japanStatusLabel: string;
  stepStatus: string;
  hasApprovedJapanSop: boolean;
  explicitInstructionText?: string;
  destructiveCleanupRequested: boolean;
  destructiveGatesSatisfied: boolean;
}

export interface WorkflowConfigurationItem {
  id: string;
  category: string;
  configKey: string;
  configValueJson: string;
  description?: string;
  isActive: boolean;
}
