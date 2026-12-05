import { resolveApiAssetUrl } from '../../api/apiUrl';
import React, { useState, useEffect, useMemo } from 'react';
import { Banner } from '@astryxdesign/core/Banner';
import { useMediaQuery } from '@astryxdesign/core/hooks';
import { FileInput } from '@astryxdesign/core/FileInput';
import { Card } from '@astryxdesign/core/Card';
import { QuotingTable as Table, pixel, proportional } from '../../components/common/QuotingTable';
import { Badge } from '@astryxdesign/core/Badge';
import { Button } from '../../components/common/Button';
import { Selector } from '@astryxdesign/core/Selector';
import { Heading, Text } from '@astryxdesign/core/Text';
import { HStack, VStack } from '@astryxdesign/core/Layout';
import { Grid } from '@astryxdesign/core/Grid';
import { TextInput } from '@astryxdesign/core/TextInput';
import { NumberInput } from '@astryxdesign/core/NumberInput';
import { TextArea } from '@astryxdesign/core/TextArea';
import { Divider } from '@astryxdesign/core/Divider';
import { EmptyState } from '@astryxdesign/core/EmptyState';
import { Drawer, DrawerHeader } from '@astryxdesign/core/Drawer';
import { Dialog } from '@astryxdesign/core/Dialog';
import { HoverCard } from '@astryxdesign/core/HoverCard';
import { Pagination } from '@astryxdesign/core/Pagination';
import { Skeleton } from '@astryxdesign/core/Skeleton';
import { ConfirmationDialog as AlertDialog } from '../../components/common/ConfirmationDialog';
import { useToast } from '@astryxdesign/core/Toast';
import { Field } from '@astryxdesign/core/Field';
import { FieldStatus } from '@astryxdesign/core/FieldStatus';
import { InputGroup, InputGroupText } from '@astryxdesign/core/InputGroup';
import { Switch } from '@astryxdesign/core/Switch';
import { Icon } from '@astryxdesign/core/Icon';
import {
  PlusIcon,
  PencilSquareIcon,
  TrashIcon,
  CubeIcon,
  CheckIcon, XMarkIcon, ArrowPathIcon, FunnelIcon,
} from '@heroicons/react/24/outline';
import RowActions from '../../components/common/RowActions';
import { quotingProductGroupApi } from '../../api/quotingProductGroupApi';
import { quotingProductApi } from '../../api/quotingProductApi';
import { useAuth } from '../../contexts/AuthContext';

function formatVnd(amount) {
  return new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND', minimumFractionDigits: 0, maximumFractionDigits: 2 }).format(amount || 0);
}

export default function ProductCatalogPage() {
  const { isAdmin } = useAuth();
  const isMobile = useMediaQuery('(max-width: 767px)');
  const [loadError, setLoadError] = useState(null);
  const [deleting, setDeleting] = useState(false);
  const [products, setProducts] = useState([]);
  const [groups, setGroups] = useState([]);
  const [loading, setLoading] = useState(true);
  const [searchTerm, setSearchTerm] = useState('');
  const [selectedCategory, setSelectedCategory] = useState('ALL');
  const [viewingProductImage, setViewingProductImage] = useState(null);

  // Pagination state
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);

  const categoryFilterOptions = useMemo(() => [
    { label: 'Tất cả nhóm sản phẩm', value: 'ALL' },
    ...groups.map((group) => ({ value: group.id, label: group.name })),
  ], [groups]);

  // Form Drawer State
  const [isFormOpen, setIsFormOpen] = useState(false);
  const [editingProduct, setEditingProduct] = useState(null);
  const [code, setCode] = useState('');
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [unit, setUnit] = useState('Gói');
  const [price, setPrice] = useState(25000);
  const [groupId, setGroupId] = useState('');
  const [imageUrl, setImageUrl] = useState('');
  const [imageFile, setImageFile] = useState(null);
  const [imagePreview, setImagePreview] = useState('');
  const [uploadingImage, setUploadingImage] = useState(false);
  const [isActive, setIsActive] = useState(true);
  const [saving, setSaving] = useState(false);
  const [errorMessage, setErrorMessage] = useState(null);

  // Delete Alert State
  const [isDeleteOpen, setIsDeleteOpen] = useState(false);
  const [deletingProductId, setDeletingProductId] = useState(null);

  const toast = useToast();

  const fetchProducts = async () => {
    try {
      setLoading(true);
      const [res, groupList] = await Promise.all([quotingProductApi.getProducts({ includeInactive: true }), quotingProductGroupApi.getGroups({ includeInactive: true })]);
      setGroups(groupList);
      setProducts(res || []);
      setLoadError(null);
    } catch (error) {
      setLoadError(error.message || 'Không thể tải sản phẩm. Vui lòng thử lại.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchProducts();
  }, []);

  useEffect(() => {
    if (!imageFile || !URL.createObjectURL) { setImagePreview(''); return; }
    const url = URL.createObjectURL(imageFile);
    setImagePreview(url);
    return () => URL.revokeObjectURL(url);
  }, [imageFile]);

  const handleImageChange = (file) => {
    if (file && (!['image/png', 'image/jpeg'].includes(file.type) || file.size > 5 * 1024 * 1024)) {
      setErrorMessage('Chọn ảnh JPG hoặc PNG, dung lượng tối đa 5 MB.'); return;
    }
    setErrorMessage(null); setImageFile(file);
  };

  const handleFormOpenChange = (open) => {
    if (saving) return;
    setIsFormOpen(open);
    if (!open) setImageFile(null);
  };

  const handleOpenAdd = () => {
    setEditingProduct(null);
    setCode(`SP-${Date.now().toString(36).toUpperCase()}`);
    setName('');
    setDescription('');
    setUnit('Gói');
    setPrice(25000);
    setGroupId(groups.find((group) => group.isActive)?.id || '');
    setImageUrl('');
    setImageFile(null);
    setIsActive(true);
    setErrorMessage(null);
    setIsFormOpen(true);
  };

  const handleOpenEdit = (p) => {
    setEditingProduct(p);
    setCode(p.code);
    setName(p.name);
    setDescription(p.description || '');
    setUnit(p.unit);
    setPrice(p.price);
    setGroupId(p.groupId || groups.find((group) => group.name === p.category)?.id || '');
    setImageUrl(p.imageUrl || '');
    setImageFile(null);
    setIsActive(p.isActive);
    setErrorMessage(null);
    setIsFormOpen(true);
  };

  const handleSave = async () => {
    if (saving || !isAdmin) return;
    if (!code.trim() || !name.trim()) {
      setErrorMessage('Mã và Tên sản phẩm không được để trống.');
      return;
    }

    if (!groupId) { setErrorMessage('Chọn nhóm sản phẩm trong danh mục.'); return; }
    if (!unit.trim() || price === null || !Number.isFinite(Number(price)) || Number(price) < 0) { setErrorMessage('Nhập đơn vị tính và đơn giá không âm.'); return; }
    try {
      setSaving(true);
      setErrorMessage(null);
      let savedImageUrl = imageUrl;
      if (imageFile) {
        setUploadingImage(true);
        try {
          const uploaded = await quotingProductApi.uploadImage(imageFile);
          if (!uploaded?.image?.imageUrl) throw new Error('Chưa thể lưu ảnh sản phẩm. Vui lòng thử lại.');
          savedImageUrl = uploaded.image.imageUrl;
          setImageUrl(savedImageUrl); setImageFile(null);
        } finally { setUploadingImage(false); }
      }
      if (editingProduct) {
        await quotingProductApi.updateProduct(editingProduct.id, {
          code,
          name,
          description,
          unit,
          price: Number(price) || 0,
          groupId,
          category: groups.find((group) => group.id === groupId)?.name,
          imageUrl: savedImageUrl,
          isActive,
        });
        toast({ body: `Cập nhật sản phẩm ${name} thành công.`, type: 'info' });
      } else {
        await quotingProductApi.createProduct({
          code,
          name,
          description,
          unit,
          price: Number(price) || 0,
          groupId,
          category: groups.find((group) => group.id === groupId)?.name,
          imageUrl: savedImageUrl,
          isActive,
        });
        toast({ body: `Thêm mới sản phẩm ${name} thành công.`, type: 'info' });
      }
      setIsFormOpen(false);
      fetchProducts();
    } catch (err) {
      const msg = err?.message || 'Lỗi khi lưu sản phẩm.';
      setErrorMessage(msg);
      toast({ body: msg, type: 'error' });
    } finally {
      setSaving(false);
    }
  };

  const handleConfirmDelete = (id) => {
    setDeletingProductId(id);
    setIsDeleteOpen(true);
  };

  const executeDelete = async () => {
    if (!deletingProductId || deleting || !isAdmin) return;
    setDeleting(true);
    try {
      await quotingProductApi.deleteProduct(deletingProductId);
      setIsDeleteOpen(false);
      toast({ body: 'Đã xóa sản phẩm khỏi danh mục.', type: 'info' });
      fetchProducts();
    } catch (err) {
      toast({ body: err.message || 'Không thể xóa sản phẩm. Vui lòng thử lại.', type: 'error' });
    } finally { setDeleting(false); }
  };

  const visibleProducts = useMemo(() => {
    let result = products;
    if (selectedCategory !== 'ALL') {
      result = result.filter((p) => p.groupId === selectedCategory);
    }
    if (searchTerm.trim()) {
      const q = searchTerm.trim().toLowerCase();
      result = result.filter(
        (p) =>
          p.name?.toLowerCase().includes(q) ||
          p.code?.toLowerCase().includes(q) ||
          p.category?.toLowerCase().includes(q)
      );
    }
    return result;
  }, [products, searchTerm, selectedCategory]);

  useEffect(() => {
    setPage(1);
  }, [searchTerm, selectedCategory]);

  useEffect(() => { setPage((current) => Math.min(current, Math.max(1, Math.ceil(visibleProducts.length / pageSize)))); }, [visibleProducts.length, pageSize]);

  const paginatedProducts = useMemo(() => {
    const start = (page - 1) * pageSize;
    return visibleProducts.slice(start, start + pageSize);
  }, [visibleProducts, page, pageSize]);

  const columns = useMemo(
    () => [
      {
        key: 'image',
        header: 'Hình ảnh',
        width: pixel(80),
        renderCell: (row) =>
          row.imageUrl ? (
            <HoverCard
              placement="end"
              content={
                <div style={{ padding: 12, width: 220, textAlign: 'center' }}>
                  <img
                    src={resolveApiAssetUrl(row.imageUrl)}
                    alt={row.name}
                    className="product-image-hover-preview"
                  />
                  <Text type="label" weight="bold">{row.name}</Text>
                  {row.description && (
                    <Text type="supporting" color="secondary" size="sm" style={{ marginTop: 4 }}>
                      {row.description}
                    </Text>
                  )}
                </div>
              }
            >
              <ProductImageButton product={row} onView={setViewingProductImage} />
            </HoverCard>
          ) : (
            <div
              style={{
                width: 44,
                height: 44,
                borderRadius: 6,
                backgroundColor: 'var(--color-background-surface)',
                border: '1px solid var(--color-border)',
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'center',
              }}
            >
              <Icon icon={CubeIcon} size="sm" color="secondary" />
            </div>
          ),
      },
      {
        key: 'code',
        header: 'Mã sản phẩm',
        width: pixel(110),
        renderCell: (row) => (
          <Text type="body" weight="semibold">
            {row.code}
          </Text>
        ),
      },
      {
        key: 'name',
        header: 'Tên sản phẩm và mô tả',
        width: proportional(1, { minWidth: 220 }),
        renderCell: (row) => (
          <HoverCard
            placement="above"
            content={
              <div style={{ padding: 12, maxWidth: 260 }}>
                <Text type="label" weight="bold">{row.name}</Text>
                <div style={{ marginTop: 4 }}>
                  <Text type="supporting" color="secondary">
                    {row.description || 'Chưa có thông tin mô tả nguyên liệu.'}
                  </Text>
                </div>
              </div>
            }
          >
            <VStack gap={0.5} style={{ cursor: 'pointer' }}>
              <Text type="body" weight="semibold">
                {row.name}
              </Text>
              {row.description && (
                <Text type="supporting" color="secondary" size="sm">
                  {row.description}
                </Text>
              )}
            </VStack>
          </HoverCard>
        ),
      },
      {
        key: 'category',
        header: 'Nhóm sản phẩm',
        width: pixel(180),
        renderCell: (row) => (
          <Badge label={row.category || 'Chung'} variant="neutral" />
        ),
      },
      {
        key: 'unit',
        header: 'ĐVT',
        width: pixel(100),
        renderCell: (row) => (
          <Badge label={row.unit || 'Gói'} variant="neutral" />
        ),
      },
      {
        key: 'price',
        header: 'Giá danh mục (VNĐ)',
        width: pixel(140),
        renderCell: (row) => (
          <Text type="body" weight="semibold">
            {formatVnd(row.price)}
          </Text>
        ),
      },
      {
        key: 'status',
        header: 'Trạng thái',
        width: pixel(130),
        renderCell: (row) => (
          <Badge
            label={row.isActive ? 'Đang bán' : 'Tạm ngưng'}
            variant={row.isActive ? 'success' : 'neutral'}
          />
        ),
      },
      {
        key: 'actions',
        header: 'Thao tác',
        width: pixel(140),
        renderCell: (row) => <RowActions label={row.name} actions={[
          isAdmin && { label: 'Sửa sản phẩm', icon: PencilSquareIcon, onClick: () => handleOpenEdit(row) },
          isAdmin && { label: 'Xóa sản phẩm', icon: TrashIcon, destructive: true, onClick: () => handleConfirmDelete(row.id) },
        ]} />,
      },
    ].filter((column) => column.key !== 'actions' || isAdmin),
    [isAdmin, groups]
  );

  return (
    <VStack gap={6}>
      {/* Header */}
      <HStack gap={3} vAlign="center" hAlign="between" wrap="wrap">
        <VStack gap={1}>
          <Heading level={1}>Danh mục sản phẩm</Heading>
          <Text type="body" color="secondary">
            Khai báo và quản lý mã sản phẩm, giá bán, hình ảnh, đơn vị tính chuẩn mẫu OnePortal Báo giá
          </Text>
        </VStack>
        <Button
          variant="primary"
          label="Thêm sản phẩm"
          icon={<Icon icon={PlusIcon} size="sm" />}
          onClick={handleOpenAdd}
          isDisabled={!isAdmin || loading || !groups.some((group) => group.isActive)}
        />
      </HStack>

      {/* Drawer Form thay thế Inline Card Form */}
      <Drawer
        isOpen={isFormOpen}
        onOpenChange={handleFormOpenChange}
        side="end"
        width={520}
        label={editingProduct ? 'Sửa sản phẩm' : 'Thêm sản phẩm'}
      >
        <div style={{ padding: '24px' }}>
          <VStack gap={5}>
            <DrawerHeader
              title={editingProduct ? 'Sửa sản phẩm' : 'Thêm sản phẩm'}
              onOpenChange={handleFormOpenChange}
            />

            {errorMessage && (
              <FieldStatus type="error" message={errorMessage} />
            )}

            <VStack gap={4}>
              <Grid className="quoting-grid" columns={{ minWidth: 200, repeat: 'fit' }} gap={4}>
                <Field label="Mã sản phẩm (SKU)" inputID="product-field-1" labelID="product-field-1-label" status={errorMessage && !code.trim() ? { type: 'error' } : undefined}>
                  <TextInput
                    id="product-field-1" aria-labelledby="product-field-1-label"
                  label="Mã sản phẩm"
                    isLabelHidden
                    value={code}
                    onChange={setCode}
                    placeholder="VD: CB-01"
                    isDisabled={!!editingProduct}
                  />
                </Field>

                <Field label="Tên sản phẩm" inputID="product-field-2" labelID="product-field-2-label" status={errorMessage && !name.trim() ? { type: 'error' } : undefined}>
                  <TextInput
                    id="product-field-2" aria-labelledby="product-field-2-label"
                  label="Tên sản phẩm"
                    isLabelHidden
                    value={name}
                    onChange={setName}
                    placeholder="VD: COMBO NGUYÊN BẢN BAO NGON"
                  />
                </Field>
              </Grid>

              <Field label="Thành phần / mô tả" inputID="product-field-3" labelID="product-field-3-label">
                <TextArea
                  label="Thành phần / mô tả" isLabelHidden
                  id="product-field-3" aria-labelledby="product-field-3-label"
                  value={description}
                  onChange={setDescription}
                  placeholder="Surimi hải sản, cá viên, bò viên, chả cá cốm..."
                  rows={3}
                />
              </Field>

              <Grid className="quoting-grid" columns={{ minWidth: 140, repeat: 'fit' }} gap={4}>
                <Field label="Đơn vị tính" inputID="product-field-4" labelID="product-field-4-label">
                  <TextInput
                    label="Đơn vị tính" isLabelHidden
                  id="product-field-4" aria-labelledby="product-field-4-label"
                  value={unit}
                    onChange={setUnit}
                    placeholder="GÓI, 10 QUE/GÓI..."
                  />
                </Field>

                <InputGroup label="Giá danh mục">
                  <NumberInput
                    value={price}
                    onChange={setPrice}
                    min={0}
                    step={1000}
                  />
                  <InputGroupText>VNĐ</InputGroupText>
                </InputGroup>
              </Grid>

              <Field label="Nhóm sản phẩm" inputID="product-field-5" labelID="product-field-5-label">
                <Selector label="Nhóm sản phẩm" isLabelHidden id="product-field-5" aria-labelledby="product-field-5-label"
                  value={groupId || undefined} onChange={setGroupId} hasSearch placeholder="Chọn nhóm sản phẩm"
                  options={groups.filter((group) => (group.isActive || group.id === groupId) && !group.isDeleted).map((group) => ({ value: group.id, label: group.name }))} />
              </Field>

              <FileInput label="Ảnh sản phẩm" value={imageFile} onChange={handleImageChange} accept="image/jpeg,image/png" maxSize={5 * 1024 * 1024}
                mode="dropzone" isDisabled={saving || uploadingImage || !isAdmin} description="Chọn ảnh gốc JPG hoặc PNG, tối đa 5 MB. Cạnh dài nên từ 1.600 px để xem rõ trên Reelmark. Ảnh được tải lên khi lưu sản phẩm." placeholder="Chọn ảnh từ thiết bị" />
              {uploadingImage && <Skeleton height={64} aria-label="Đang tải ảnh sản phẩm" />}
              {(imagePreview || imageUrl) && <VStack gap={2}>
                <img src={imagePreview || resolveApiAssetUrl(imageUrl)} alt="Ảnh sản phẩm đang chọn" className="product-image-preview" />
                <Button icon={<Icon icon={TrashIcon} size="sm" />} label="Xóa ảnh" variant="secondary" isDisabled={saving || !isAdmin} onClick={() => { setImageFile(null); setImageUrl(''); }} />
              </VStack>}

              <HStack vAlign="center" gap={3}>
                <Switch
                  label="Đang bán"
                  value={isActive}
                  onChange={setIsActive}
                />
              </HStack>
            </VStack>

            <Divider />

            <HStack gap={3} hAlign="end">
              <Button icon={<Icon icon={XMarkIcon} size="sm" />}
                variant="secondary"
                label="Hủy"
                onClick={() => handleFormOpenChange(false)}
              />
              <Button
                variant="primary"
                label={uploadingImage ? 'Đang tải ảnh...' : saving ? 'Đang lưu...' : 'Lưu sản phẩm'}
                icon={<Icon icon={CheckIcon} size="sm" />}
                onClick={handleSave}
                isLoading={saving}
              />
            </HStack>
          </VStack>
        </div>
      </Drawer>

      {/* Confirmation AlertDialog for Deletion */}
      <AlertDialog
        isOpen={isDeleteOpen}
        onOpenChange={setIsDeleteOpen}
        title="Xác nhận xóa sản phẩm"
        description="Bạn có chắc chắn muốn xóa sản phẩm này khỏi danh mục? Thao tác này không thể hoàn tác."
        actionLabel="Xóa sản phẩm"
        actionVariant="destructive"
        onAction={executeDelete}
        isActionLoading={deleting}
        cancelLabel="Hủy"
      />

      {/* Filter & Search Bar */}
      <HStack gap={3} vAlign="center" hAlign="between" wrap="wrap">
        <HStack gap={2} vAlign="center">
          <Text type="body" weight="medium">
            Phân loại:
          </Text>
          <div style={{ width: 220 }}>
            <Selector
              label="Nhóm sản phẩm" isLabelHidden
              options={categoryFilterOptions}
              value={selectedCategory}
              onChange={setSelectedCategory}
            />
          </div>
        </HStack>
        <div style={{ width: 320, maxWidth: '100%' }}>
          <TextInput
            label="Tìm kiếm sản phẩm"
            isLabelHidden
            placeholder="Tìm theo tên, mã sản phẩm..."
            value={searchTerm}
            onChange={setSearchTerm}
          />
        </div>
      </HStack>

      {loadError && <Banner status="error" title="Không thể tải sản phẩm" description={loadError} />}
      {loadError && <Button icon={<Icon icon={ArrowPathIcon} size="sm" />} label="Thử lại" onClick={fetchProducts} />}
      {/* Main Table or Skeleton */}
      <Card padding={0}>
        {loading ? (
          <div style={{ padding: 24 }}>
            <VStack gap={3}>
              <Skeleton height={44} width="100%" radius={2} index={0} />
              <Skeleton height={44} width="100%" radius={2} index={1} />
              <Skeleton height={44} width="100%" radius={2} index={2} />
              <Skeleton height={44} width="100%" radius={3} index={3} />
            </VStack>
          </div>
        ) : visibleProducts.length === 0 ? (
          <div style={{ padding: 48 }}>
            <EmptyState
              title="Không tìm thấy sản phẩm"
              description="Không có sản phẩm nào phù hợp với bộ lọc tìm kiếm hiện tại."
              actions={
                <Button icon={<Icon icon={FunnelIcon} size="sm" />}
                  variant="secondary"
                  label="Xóa bộ lọc"
                  onClick={() => {
                    setSearchTerm('');
                    setSelectedCategory('ALL');
                  }}
                />
              }
            />
          </div>
        ) : (
          <>
            {isMobile ? (
              <VStack gap={3} className="product-mobile-list" aria-label="Danh sách sản phẩm trên điện thoại">
                {paginatedProducts.map((product) => (
                  <Card key={product.id} padding={4} aria-label={`Sản phẩm ${product.code}`}>
                    <VStack gap={3}>
                      <HStack gap={3} vAlign="start">
                        {product.imageUrl && <ProductImageButton product={product} onView={setViewingProductImage} isMobile />}
                        <VStack gap={1} className="product-mobile-title">
                          <Text type="supporting" color="secondary">{product.code}</Text>
                          <Heading level={2}>{product.name}</Heading>
                          <Badge label={product.isActive ? 'Đang bán' : 'Tạm ngưng'} variant={product.isActive ? 'success' : 'neutral'} />
                        </VStack>
                      </HStack>
                      <Text type="body">{product.description || 'Chưa có mô tả.'}</Text>
                      <VStack gap={1}>
                        <Text type="body"><strong>Nhóm sản phẩm:</strong> <Badge label={product.category || 'Chưa phân loại'} variant="neutral" /></Text>
                        <Text type="body"><strong>Đơn vị tính:</strong> <Badge label={product.unit || '—'} variant="neutral" /></Text>
                        <Text type="body" weight="semibold">Giá danh mục: {formatVnd(product.price)}</Text>
                      </VStack>
                      {isAdmin && <RowActions label={product.name} actions={[
                        { label: 'Sửa sản phẩm', icon: PencilSquareIcon, onClick: () => handleOpenEdit(product) },
                        { label: 'Xóa sản phẩm', icon: TrashIcon, destructive: true, onClick: () => handleConfirmDelete(product.id) },
                      ]} />}
                    </VStack>
                  </Card>
                ))}
              </VStack>
            ) : <Table data={paginatedProducts} columns={columns} idKey="id" density="balanced" hasHover />}
            {visibleProducts.length > 0 && (
              <div style={{ padding: '16px 20px', display: 'flex', justifyContent: 'flex-end', borderTop: '1px solid var(--color-border)' }}>
                <Pagination
                  page={page}
                  onChange={setPage}
                  totalItems={visibleProducts.length}
                  pageSize={pageSize}
                  pageSizeOptions={[10, 20, 50]}
                  onPageSizeChange={(size) => { setPageSize(size); setPage(1); }}
                />
              </div>
            )}
          </>
        )}
      </Card>
      {viewingProductImage && <Dialog isOpen onOpenChange={(open) => { if (!open) setViewingProductImage(null); }}
        width={760} aria-label={`Ảnh sản phẩm ${viewingProductImage.name}`}>
        <VStack gap={4}>
          <HStack gap={3} vAlign="center" hAlign="between">
            <Heading level={2}>{viewingProductImage.name}</Heading>
            <Button label="Đóng" variant="ghost" onClick={() => setViewingProductImage(null)} data-autofocus />
          </HStack>
          <img src={resolveApiAssetUrl(viewingProductImage.imageUrl)} alt={viewingProductImage.name} className="product-image-full-preview" />
        </VStack>
      </Dialog>}
    </VStack>
  );
}

function ProductImageButton({ product, onView, isMobile = false }) {
  return <button type="button" className={`product-image-button${isMobile ? ' product-mobile-image' : ''}`}
    aria-label={`Xem ảnh ${product.name}`} aria-haspopup="dialog" onClick={() => onView(product)}>
    <img src={resolveApiAssetUrl(product.imageUrl)} alt={product.name} loading="lazy" decoding="async" />
  </button>;
}
