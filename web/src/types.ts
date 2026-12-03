// Espelham os DTOs da API (Donatin.Api/DTOs)
export interface AuthResponse {
  token: string;
  userId: string;
  name: string;
  email: string
}

export interface LoginRequest {
  email: string;
  password: string
}

export interface RegisterRequest {
  name: string
  cpfCnpj?: string // só dígitos; apenas CNPJ (14). Sem CNPJ = pessoa física
  phone: string // (XX) XXXXX-XXXX
  cep?: string // 8 dígitos (só instituição)
  street?: string
  neighborhood?: string
  number?: string
  complement?: string
  city: string
  uf: string
  aboutMe?: string
  profilePhotoUrl?: string
  email: string
  password: string
}

// Espelha UserResponseDTO (GET /users/me). Campos opcionais da API chegam como null
export interface UserProfile {
  id: string
  name: string
  cpfCnpj: string | null
  phone: string
  cep: string | null
  street: string | null
  neighborhood: string | null
  number: string | null
  complement: string | null
  city: string
  uf: string
  email: string
  profilePhotoUrl: string | null
  aboutMe: string | null
  createdAt: string
}

// Espelha UserUpdateDTO (PUT /users/me). Endereço só é salvo para instituição
export interface UserUpdateRequest {
  name: string
  phone: string
  cep?: string
  street?: string
  neighborhood?: string
  number?: string
  complement?: string
  city: string
  uf: string
  aboutMe: string
  profilePhotoUrl?: string
}

// Espelha PublicUserDTO (GET /users/{id}/public). CNPJ, telefone e endereço só vêm para instituição
export interface PublicProfile {
  id: string
  name: string
  aboutMe: string | null
  profilePhotoUrl: string | null
  city: string
  uf: string
  isInstitution: boolean
  cpfCnpj: string | null
  phone: string | null
  address: string | null
}

// Espelha InstitutionDTO (GET /institutions, RF13)
export interface Institution {
  profile: PublicProfile
  activeCampaigns: number
}

// Espelha PagedResponseDTO (GET /campaigns e GET /advertisements)
export interface Page<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

// Espelha CampaignResponseDTO (GET /campaigns)
export type CampaignCategory = 'Animais' | 'Educacao' | 'Roupas' | 'Higiene' | 'Lazer' | 'Outros'
export type ReceiveOption = 'Coleta' | 'Entrega' | 'ColetaOuEntrega'

export interface Campaign {
  id: string
  title: string
  description: string
  category: CampaignCategory
  product: string
  goalAmount: number
  currentAmount: number
  isGoalReached: boolean
  receiveOption: ReceiveOption
  imageUrl: string | null
  isActive: boolean
  hasExpired: boolean
  createdAt: string
  conclusionDate: string
  userId: string
  ownerCampaignName: string | null
  ownerCampaignCity: string | null
  ownerCampaignUf: string | null
  campaignDeliveryAddress: string | null
  // endereço de entrega separado (usado no formulário de edição)
  deliveryCep: string | null
  deliveryStreet: string | null
  deliveryNeighborhood: string | null
  deliveryNumber: string | null
  deliveryComplement: string | null
  deliveryCity: string | null
  deliveryUf: string | null
}

export interface CampaignRequest {
  title: string
  description: string
  category: CampaignCategory
  product: string
  goalAmount: number
  receiveOption: ReceiveOption
  conclusionDate: string // ISO em UTC
  imageUrl?: string
  deliveryCep?: string
  deliveryStreet?: string
  deliveryNeighborhood?: string
  deliveryNumber?: string
  deliveryComplement?: string
  deliveryCity?: string
  deliveryUf?: string
}

// Espelham os DTOs de GET /impact/mine e GET /impact (RF27)
export interface CategoryImpact {
  category: CampaignCategory
  items: number
}

export interface MyImpact {
  itemsDonated: number
  completedDonations: number
  campaignsHelped: number
  byCategory: CategoryImpact[]
  itemsReceived: number
}

export interface PlatformImpact {
  itemsDonated: number
  completedDonations: number
  institutions: number
  activeCampaigns: number
}

export type DonationMethod = 'Coleta' | 'Entrega'
export type DonationStatus = 'Concluida' | 'Pendente' | 'Expirada' | 'Cancelada'

export interface Donation {
  id: string
  quantity: number
  notes: string | null
  donationMethod: DonationMethod
  donatedAt: string
  status: DonationStatus
  isAnonymous: boolean
  userId: string | null
  donorName: string | null
  donorPhone: string | null
  donorCep: string | null
  donorStreet: string | null
  donorNeighborhood: string | null
  donorNumber: string | null
  donorComplement: string | null
  campaignId: string
  campaignTitle: string | null
  campaignOwnerId: string | null
  campaignOwnerName: string | null
  campaignOwnerPhone: string | null
  campaignDeliveryAddress: string | null
}

// PUT /donations/{id} (RF09): a campanha não muda e a data muda pelo reagendamento
export interface DonationUpdateRequest {
  quantity: number
  notes?: string
  donationMethod: DonationMethod
  donorCep?: string
  donorStreet?: string
  donorNeighborhood?: string
  donorNumber?: string
  donorComplement?: string
  isAnonymous: boolean
}

export interface DonationRequest extends DonationUpdateRequest {
  campaignId: string
  scheduleDate: string
}

export type ScheduleStatus = 'Confirmado' | 'Recusado'

export interface Schedule {
  id: string
  scheduleDate: string
  status: ScheduleStatus
  cancellationReason: string | null
  createdAt: string
  viewerRole: 'Donor' | 'Owner' | 'Requester'
  donationId: string | null
  donationMethod: DonationMethod
  donationStatus: DonationStatus
  quantity: number
  donorName: string | null
  campaignId: string | null
  campaignTitle: string | null
  campaignOwnerName: string | null
  itemRequestId: string | null
  advertisementId: string | null
  advertisementTitle: string | null
}

export type NotificationType = | 'DoacaoRecebida' | 'ReagendamentoSolicitado' | 'Reagendado' | 'DoacaoConcluida' | 'DoacaoCancelada' | 'DoacaoExpirada' | 'Lembrete' | 'DoacaoEditada'

export interface AppNotification {
  id: string
  type: NotificationType
  content: string
  read: boolean
  createdAt: string
  donationId: string | null
  itemRequestId: string | null
}

// Espelha AdvertisementResponseDTO (GET /advertisements): quem tem um item oferece para quem precisar
export interface Advertisement {
  id: string
  title: string
  description: string
  category: CampaignCategory
  item: string
  quantity: number
  deliveredAmount: number
  availableAmount: number
  isSoldOut: boolean
  receiveOption: ReceiveOption // Coleta: quem pedir busca · Entrega: o dono leva
  imageUrl: string | null
  isActive: boolean
  createdAt: string
  userId: string
  ownerName: string | null
  ownerCity: string | null
  ownerUf: string | null
  pickupAddress: string | null
  // endereço separado (usado no formulário de edição)
  pickupCep: string | null
  pickupStreet: string | null
  pickupNeighborhood: string | null
  pickupNumber: string | null
  pickupComplement: string | null
  pickupCity: string | null
  pickupUf: string | null
}

// POST /advertisements e PUT /advertisements/{id}
export interface AdvertisementRequest {
  title: string
  description: string
  category: CampaignCategory
  item: string
  quantity: number
  receiveOption: ReceiveOption
  imageUrl?: string
  pickupCep?: string
  pickupStreet?: string
  pickupNeighborhood?: string
  pickupNumber?: string
  pickupComplement?: string
  pickupCity?: string
  pickupUf?: string
}

// Espelha ItemRequestResponseDTO (GET /item-requests/...): o pedido de um item anunciado
export interface ItemRequest {
  id: string
  quantity: number
  notes: string | null
  donationMethod: DonationMethod
  status: DonationStatus
  requestedAt: string
  deliveredAt: string | null
  viewerRole: 'Requester' | 'Owner'
  userId: string
  requesterName: string | null
  requesterPhone: string | null
  requesterAddress: string | null // só na entrega
  advertisementId: string
  advertisementTitle: string | null
  advertisementItem: string | null
  advertisementOwnerId: string | null
  advertisementOwnerName: string | null
  advertisementOwnerPhone: string | null
  pickupAddress: string | null // só na coleta
  scheduleId: string | null
  scheduleDate: string | null
  scheduleStatus: ScheduleStatus | null
  cancellationReason: string | null
}

// POST /item-requests
export interface ItemRequestRequest {
  advertisementId: string
  quantity: number
  notes?: string
  donationMethod: DonationMethod
  requesterCep?: string
  requesterStreet?: string
  requesterNeighborhood?: string
  requesterNumber?: string
  requesterComplement?: string
  scheduleDate: string
}
