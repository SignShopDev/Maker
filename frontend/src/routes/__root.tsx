import { createRootRoute, Outlet } from "@tanstack/react-router";
import { TanStackRouterDevtools } from "@tanstack/react-router-devtools";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { Toaster } from "@/shared/components/sonner";

const queryClient = new QueryClient();

const RootLayout = () => {

  return (
      <QueryClientProvider client={queryClient}>
          <Outlet />
        <TanStackRouterDevtools />
        <Toaster />
      </QueryClientProvider>
  );
};

export const Route = createRootRoute({ component: RootLayout });