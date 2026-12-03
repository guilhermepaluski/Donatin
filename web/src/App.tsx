import { useEffect } from 'react'
import { BrowserRouter, Navigate, Route, Routes, useLocation } from 'react-router-dom'
import { AuthProvider } from './auth/AuthContext'
import AppLayout  from './components/AppLayout'
import RegisterPage from './pages/RegisterPage'
import LoginPage from './pages/LoginPage'
import ForgotPasswordPage from './pages/ForgotPasswordPage'
import ResetPasswordPage from './pages/ResetPasswordPage'
import HomePage from './pages/HomePage'
import CampaignsPage from './pages/CampaignsPage'
import CampaignDetailsPage from './pages/CampaignDetailsPage'
import InstitutionsPage from './pages/InstitutionsPage'
import CreateCampaignPage, { EditCampaignPage } from './pages/CreateCampaignPage'
import DonatePage, { EditDonationPage } from './pages/DonatePage'
import MyCampaignsAndDonationsPage from './pages/MyCampaignsAndDonationsPage'
import ProfilePage from './pages/ProfilePage'
import HowItWorksPage from './pages/HowItWorksPage'
import PrivacyPage from './pages/PrivacyPage'
import TermsPage from './pages/TermsPage'
import AdvertisementsPage from './pages/AdvertisementsPage'
import AdvertisementDetailsPage from './pages/AdvertisementDetailsPage'
import CreateAdvertisementPage, { EditAdvertisementPage } from './pages/CreateAdvertisementPage'
import RequestItemPage from './pages/RequestItemPage'
import MyAdvertisementsPage from './pages/MyAdvertisementsPage'
import { GuestRoute, ProtectedRoute } from './components/ProtectedRoute'

function ScrollToTop() {
  const { pathname } = useLocation()
  useEffect(() => { window.scrollTo(0, 0) }, [pathname])
  return null
}

export default function App() {
  return (
    <BrowserRouter>
      <ScrollToTop />
      <AuthProvider>
        <Routes>
          <Route element={<GuestRoute />}>
            <Route path="/register" element={<RegisterPage />} />
            <Route path="/login" element={<LoginPage />} />
            <Route path="/forgot-password" element={<ForgotPasswordPage />} />
            <Route path="/reset-password" element={<ResetPasswordPage />} />
          </Route>

          <Route element={<AppLayout />}>
            <Route path="/" element={<HomePage />} />
            <Route path="/campaigns" element={<CampaignsPage />} />
            <Route path="/campaigns/:id" element={<CampaignDetailsPage />} />
            <Route path="/advertisements" element={<AdvertisementsPage />} />
            <Route path="/advertisements/:id" element={<AdvertisementDetailsPage />} />
            <Route path="/institutions" element={<InstitutionsPage />} />
            <Route path="/users/:id" element={<ProfilePage />} />
            <Route path="/how-it-works" element={<HowItWorksPage />} />
            <Route path="/privacy" element={<PrivacyPage />} />
            <Route path="/terms" element={<TermsPage />} />

            <Route element={<ProtectedRoute />}>
              <Route path="/create-campaign" element={<CreateCampaignPage />} />
              <Route path="/campaigns/:id/edit" element={<EditCampaignPage />} />
              <Route path="/campaigns/:id/donate" element={<DonatePage />} />
              <Route path="/donations/:id/edit" element={<EditDonationPage />} />
              <Route path="/my-donations" element={<MyCampaignsAndDonationsPage />} />
              <Route path="/create-advertisement" element={<CreateAdvertisementPage />} />
              <Route path="/advertisements/:id/edit" element={<EditAdvertisementPage />} />
              <Route path="/advertisements/:id/request" element={<RequestItemPage />} />
              <Route path="/my-advertisements" element={<MyAdvertisementsPage />} />
              <Route path="/profile" element={<ProfilePage />} />
            </Route>
          </Route>

          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </AuthProvider>
    </BrowserRouter>
  )
}